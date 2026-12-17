using System;
using System.Configuration;

namespace BSManager
{
    internal class Lighthouse
    {
        public string Name { get; private set; }
        public ulong Address { get; private set; }
        public bool ProcessDone { get; set; }
        public bool PoweredOn { get; set; }
        public bool V2PoweredOn { get; set; }
        public int LastPowerState { get; set; }
        public int ErrorTotal { get; set; }
        public int OpsTotal { get; set; }
        public int CmdAttempts { get; set; }
        public short Rssi { get; set; }

        private LastCmd _lastCmd;

        private DateTime _lastCmdStamp;

        public BSManufacturer Manufacturer;

        public DateTime LastCmdStamp
        {
            get
            {
                return _lastCmdStamp;
            }
        }

        public LastCmd LastCmd
        {
            get {
                return _lastCmd;
            }
            set {
                _lastCmd = value;
                _lastCmdStamp = DateTime.Now;
            }
        }

        public Action Action { get; set; }
        public bool V2 { get; set; }

        // Retry policy for a failing command: wait RetryBaseDelay, doubled on every
        // consecutive failure (capped at RetryMaxDelay), and give up after MaxAttempts.
        // A station that gave up is retried only when a different command is wanted,
        // the HMD or the control mode changes, or from "Retry failed Base Stations".
        public const int MaxAttempts = 6;
        private static readonly TimeSpan RetryBaseDelay = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan RetryMaxDelay = TimeSpan.FromMinutes(5);

        public int ConsecutiveFailures { get; private set; }
        public DateTime NextAttempt { get; private set; } = DateTime.MinValue;
        public bool GaveUp { get; private set; }
        public string GaveUpCommand { get; private set; } = "";
        public string LastError { get; private set; } = "";
        public bool RecoveryTried { get; set; }

        // True if command may be sent now; a station that gave up on another command
        // starts over, because the wanted state changed.
        public bool CanAttempt(string command)
        {
            if (GaveUp)
            {
                if (GaveUpCommand == command) return false;
                ResetFailures();
            }
            return DateTime.Now >= NextAttempt;
        }

        // Records a failed try. Returns the delay before the next one, or null if the
        // station has now given up.
        public TimeSpan? RegisterFailure(string command, string error)
        {
            ErrorTotal++;
            ConsecutiveFailures++;
            LastError = error;
            if (ConsecutiveFailures >= MaxAttempts)
            {
                GaveUp = true;
                GaveUpCommand = command;
                NextAttempt = DateTime.MaxValue;
                return null;
            }
            double secs = RetryBaseDelay.TotalSeconds * Math.Pow(2, ConsecutiveFailures - 1);
            TimeSpan delay = TimeSpan.FromSeconds(Math.Min(secs, RetryMaxDelay.TotalSeconds));
            NextAttempt = DateTime.Now + delay;
            return delay;
        }

        public void ResetFailures()
        {
            ConsecutiveFailures = 0;
            NextAttempt = DateTime.MinValue;
            GaveUp = false;
            GaveUpCommand = "";
            LastError = "";
            RecoveryTried = false;
            CmdAttempts = 0;
        }

        public Lighthouse(string name, ulong address)
        {
            Name = name;
            Address = address;
            PoweredOn = false;
            V2PoweredOn = false;
            LastCmd = LastCmd.NONE;
            Action = Action.NONE;
            Manufacturer = BSManufacturer.HTC;
            LastPowerState = 0;
            ProcessDone = false;
            ErrorTotal = 0;
            OpsTotal = 0;
            CmdAttempts = 0;
        }

        public override bool Equals(object obj)
        {
            return obj is Lighthouse lighthouse &&
                   Name == lighthouse.Name &&
                   Address == lighthouse.Address;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Name, Address);
        }

    }

    public enum LastCmd 
    {
        NONE,
        ERROR,
        WAKEUP,
        SLEEP
    }
    public enum BSManufacturer
    {
        HTC,
        VIVE
    }
    public enum Action
    {
        NONE,
        WAKEUP,
        SLEEP
    }
}
