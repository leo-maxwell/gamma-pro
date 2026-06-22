namespace Gamma_Pro.WinForms.Models
{
    internal sealed class MonitorInfo
    {
        public MonitorInfo(int displayNumber, string deviceName, string friendlyName, bool isPrimary)
        {
            DisplayNumber = displayNumber < 1 ? 1 : displayNumber;
            DeviceName = deviceName ?? string.Empty;
            FriendlyName = friendlyName ?? string.Empty;
            IsPrimary = isPrimary;
        }

        public int DisplayNumber { get; private set; }

        public string DeviceName { get; private set; }

        public string FriendlyName { get; private set; }

        public bool IsPrimary { get; private set; }

        public override string ToString()
        {
            var displayName = string.IsNullOrWhiteSpace(FriendlyName)
                ? DeviceName
                : FriendlyName;

            return string.IsNullOrWhiteSpace(displayName)
                ? DisplayNumber.ToString()
                : string.Format("{0}: {1}", DisplayNumber, displayName);
        }
    }
}
