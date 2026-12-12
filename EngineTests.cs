// In-memory tests for Engine.cs. No service access, CLI invocations or UAC prompts.
using System;
using System.Collections.Generic;

namespace LocalRepair
{
    internal static class EngineTests
    {
        private sealed class Fake : IMachine
        {
            public bool Installed { get; set; }
            public Snapshot Current = new Snapshot(ServiceState.Running, 41);
            public readonly Queue<Link> Probes = new Queue<Link>();
            public int Checks, Elapsed, GuardAt, GuardPid;
            public string Calls = "";
            public ActionCode? Prompt;
            public ActionCode? Result;
            public Action<Fake> OnPause, OnCheck, OnStop, OnStart, OnElevation;
            public Func<Fake, bool> Guard;
            public bool DenyRead;
            public int Confirmations;
            public bool AllowRepair = true;
            public Action<Fake> OnConfirmation;
            public Link Default = Link.Healthy;

            public Fake(params Link[] replies)
            {
                Installed = true;
                foreach (Link reply in replies) Probes.Enqueue(reply);
            }
            public Snapshot ReadService()
            {
                if (DenyRead) throw new UnauthorizedAccessException();
                return Current;
            }
            public bool ConfirmRepair(ServiceState state)
            {
                ++Confirmations;
                if (Current.State != state) throw new InvalidOperationException("Consent for unexpected state");
                if (OnConfirmation != null) OnConfirmation(this);
                return AllowRepair;
            }
            public Probe Check(int ms)
            {
                Checks++;
                Link outcome = Probes.Count == 0 ? Default : Probes.Dequeue();
                if (outcome == Link.Timeout) Elapsed += ms;
                if (OnCheck != null) OnCheck(this);
                return new Probe(outcome, "100.64.0.1", outcome == Link.Warnings ? 2 : 0);
            }
            public void Pause(int ms)
            {
                Elapsed += ms;
                if (OnPause != null) OnPause(this);
            }
            public void Start()
            {
                Calls += " start";
                if (OnStart == null) Current = new Snapshot(ServiceState.Running, 42);
                else OnStart(this);
            }
            public void Stop()
            {
                Calls += " stop";
                if (OnStop == null) Current = new Snapshot(ServiceState.Stopped);
                else OnStop(this);
            }
            public bool EndVerifiedWorker(int pid)
            {
                Calls += " guard";
                GuardAt = Elapsed; GuardPid = pid;
                return Guard != null && Guard(this);
            }
            public ActionCode Elevate()
            {
                Calls += " elevate";
                if (OnElevation != null) OnElevation(this);
                ActionCode outcome = Prompt ?? Recovery.Run(this);
                Result = outcome;
                return outcome;
            }
        }

        private static int passed;
        private static void Require(bool ok, string text)
        {
            if (!ok) throw new Exception(text);
        }
        private static Display Run(string test, Fake fake, Mark expected, string calls = "",
                                   ActionCode? action = null, bool readOnly = false)
        {
            var frames = new List<Display>();
            Display result = new Engine(fake, frames.Add, readOnly).Run();
            Require(result.Done && result.Level == expected, test + ": result was " + result.Title);
            Require(result.ExitCode == (expected == Mark.Ok ? 0 : expected == Mark.Attention ? 2 : 3),
                    test + ": unexpected exit code");
            Require(fake.Calls.Trim() == calls, test + ": unexpected actions" + fake.Calls);
            if (readOnly || calls == "") Require(fake.Confirmations == 0, test + ": unexpected prompt");
            if (calls.Contains("start") || calls.Contains("stop") || calls.Contains("guard"))
                Require(fake.Confirmations == 1 && fake.AllowRepair, test + ": missing confirmation");
            Require(fake.Result == action, test + ": helper result was " + fake.Result);
            Require(fake.Elapsed < 120000, test + ": time exceeded");
            Require(frames.Count > 0 && frames[0].Marks[0] == Mark.Working && !frames[0].Done,
                    test + ": status frames are not independent");
            Require(Array.IndexOf(result.Marks, Mark.Working) == -1, test + ": incomplete row");
            Console.WriteLine("PASS  " + test);
            passed++;
            return result;
        }
        private static Fake Hung()
        {
            return new Fake(Link.Timeout, Link.Timeout, Link.Timeout, Link.Timeout);
        }
        private static void Pending(Fake f)
        {
            f.Current = new Snapshot(ServiceState.Stopping, 41);
        }
        private static bool Verified(Fake f)
        {
            f.Current = new Snapshot(ServiceState.Stopped);
            return true;
        }
        public static int Main()
        {
            try
            {
                var f = new Fake();
                var done = Run("healthy", f, Mark.Ok);
                Require(f.Checks == 1 && done.Values[2].Contains("100.64.0.1"), "healthy probe and IP");
                Run("healthy diagnostic", new Fake(), Mark.Ok, readOnly: true);
                Run("one timeout then recovered", new Fake(Link.Timeout, Link.Healthy), Mark.Ok);
                Run("probe failure then timeout", new Fake(Link.Failed, Link.Timeout), Mark.Attention);
                Run("timeout then probe failure", new Fake(Link.Timeout, Link.Failed), Mark.Attention);
                foreach (Link link in new [] { Link.Login, Link.Approval, Link.Disconnected, Link.Offline,
                                              Link.Initializing, Link.Failed, Link.Warnings })
                    Run("responsive " + link, new Fake { Default = link }, Mark.Attention);

                Run("installation missing", new Fake { Installed = false }, Mark.Error);
                Run("service missing", new Fake { Current = new Snapshot(ServiceState.Missing) }, Mark.Error);
                Run("no read access", new Fake { DenyRead = true }, Mark.Error);
                foreach (ServiceState s in new [] { ServiceState.Disabled, ServiceState.Other, ServiceState.Starting })
                    Run("no repair " + s, new Fake { Current = new Snapshot(s, 41) }, Mark.Attention);
                foreach (ServiceState s in new [] { ServiceState.Running, ServiceState.Stopping, ServiceState.Stopped })
                    Run("diagnose only " + s, new Fake { Current = new Snapshot(s, 41), Default = Link.Timeout },
                        Mark.Attention, readOnly: true);

                f = new Fake { Current = new Snapshot(ServiceState.Starting, 41) };
                f.OnPause = x => x.Current = new Snapshot(ServiceState.Running, 41);
                Run("pending start completed", f, Mark.Ok);
                f = new Fake(Link.Initializing, Link.Offline, Link.Healthy) { Current = new Snapshot(ServiceState.Stopped) };
                Run("stopped then online", f, Mark.Ok, "elevate start", ActionCode.Start);
                Require(f.Checks == 3, "post-repair health checks");
                f = new Fake { Current = new Snapshot(ServiceState.Stopped), Default = Link.Login };
                Run("stopped then needs login", f, Mark.Attention, "elevate start", ActionCode.Start);
                f = new Fake { Current = new Snapshot(ServiceState.Stopped), Default = Link.Offline };
                Run("start without connectivity", f, Mark.Attention, "elevate start", ActionCode.Start);
                f = new Fake { Current = new Snapshot(ServiceState.Stopped) };
                f.OnStart = x => { throw new InvalidOperationException(); };
                Run("start failure", f, Mark.Error, "elevate start", ActionCode.StartFailed);

                foreach (ActionCode a in new [] { ActionCode.Declined, ActionCode.NotAdmin, ActionCode.Busy, ActionCode.StillWorking })
                {
                    f = Hung(); f.Prompt = a;
                    Run("no elevated action " + a, f, Mark.Attention, "elevate", a);
                }
                Run("recovered during elevation", new Fake(Link.Timeout, Link.Timeout),
                    Mark.Ok, "elevate", ActionCode.Recheck);
                Run("recovered at final probe", new Fake(Link.Timeout, Link.Timeout, Link.Timeout),
                    Mark.Ok, "elevate", ActionCode.Recheck);
                foreach (ServiceState s in new[] { ServiceState.Stopped, ServiceState.Stopping, ServiceState.Running })
                {
                    f = Hung(); f.Current = new Snapshot(s, s == ServiceState.Stopped ? 0 : 41);
                    f.AllowRepair = false;
                    Run("decline action " + s, f, Mark.Attention, "elevate", ActionCode.Cancelled);
                    Require(f.Confirmations == 1, "one confirmation on repair path");
                }
                f = Hung(); f.OnConfirmation = x => x.Current = new Snapshot(ServiceState.Running, 99);
                f.Probes.Clear(); for (int i = 0; i < 3; ++i) f.Probes.Enqueue(Link.Timeout);
                Run("new service while confirming", f, Mark.Ok, "elevate", ActionCode.Recheck);
                f = Hung(); f.OnElevation = x => x.Installed = false;
                Run("removed during elevation", f, Mark.Attention, "elevate", ActionCode.Unsafe);
                f = Hung(); f.OnCheck = x => { if (x.Checks == 2) x.Current = new Snapshot(ServiceState.Running, 77); };
                Run("new PID before prompt", f, Mark.Attention);
                f = Hung(); f.OnCheck = x => { if (x.Checks == 3) x.Current = new Snapshot(ServiceState.Running, 77); };
                Run("new PID during elevated probe", f, Mark.Ok, "elevate", ActionCode.Recheck);
                f = Hung(); f.OnElevation = x => x.Current = new Snapshot(ServiceState.Running, 0);
                Run("invalid PID", f, Mark.Attention, "elevate", ActionCode.Unsafe);
                Run("ordinary restart", Hung(), Mark.Ok, "elevate stop start", ActionCode.Restart);
                f = Hung(); f.Default = Link.Timeout;
                Run("restart still unresponsive", f, Mark.Error, "elevate stop start", ActionCode.Restart);
                f = Hung(); f.OnStop = x => { throw new UnauthorizedAccessException(); };
                Run("stop denied", f, Mark.Error, "elevate stop", ActionCode.StopFailed);
                f = Hung(); f.OnStop = x => x.Current = new Snapshot(ServiceState.Running, 77);
                Run("SCM automatic recovery", f, Mark.Ok, "elevate stop", ActionCode.Restart);

                f = Hung(); f.OnStop = Pending; f.Guard = Verified;
                Run("hung worker recovery", f, Mark.Ok, "elevate stop guard start", ActionCode.RecoveredWorker);
                Require(f.GuardAt >= 20000 + 7500 + 8000 + 8000 && f.GuardPid == 41, "guard delay or identity");
                f = new Fake { Current = new Snapshot(ServiceState.Stopping, 41), Guard = Verified };
                Run("already stop pending", f, Mark.Ok, "elevate guard start", ActionCode.RecoveredWorker);
                f = Hung(); f.OnStop = Pending;
                Run("unknown worker", f, Mark.Attention, "elevate stop guard", ActionCode.Unsafe);
                f = Hung(); f.OnStop = x => x.Current = new Snapshot(ServiceState.Stopping, 77);
                Run("new PID during stop", f, Mark.Attention, "elevate stop", ActionCode.Unsafe);
                f = Hung(); f.OnStop = Pending; f.Guard = x => true;
                Run("SCM remains stop pending", f, Mark.Error, "elevate stop guard", ActionCode.StopFailed);
                f = Hung(); f.OnStop = Pending;
                f.OnPause = x => { if (x.Current.State == ServiceState.Stopping) x.Current = new Snapshot(ServiceState.Stopped); };
                Run("graceful delayed stop", f, Mark.Ok, "elevate stop start", ActionCode.Restart);
                f = Hung(); f.OnStop = Pending;
                f.Guard = x => { x.Current = new Snapshot(ServiceState.Stopped); throw new InvalidOperationException(); };
                Run("worker exited during guard", f, Mark.Ok, "elevate stop guard start", ActionCode.Restart);
                Console.WriteLine("All {0} in-memory cases passed.", passed);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine("FAIL  " + ex.Message); return 1; }
        }
    }
}
