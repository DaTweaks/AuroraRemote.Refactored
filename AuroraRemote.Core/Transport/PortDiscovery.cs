#nullable disable
using System.Management;
using System.Runtime.Versioning;

namespace AuroraRemote.Core.Transport
{
    internal static class PortDiscovery
    {
        [SupportedOSPlatform("windows")]
        public static void ListDevices(Action<CommandSource, string> log)
        {
            ManagementObjectSearcher searcher = new ManagementObjectSearcher("root\\cimv2",
                "SELECT * FROM Win32_PnPEntity where Caption is not null");

            foreach (ManagementObject CNCA in searcher.Get())
            {
                if (CNCA["DeviceID"].ToString().IndexOf("CNCA") > 0)
                {
                    foreach (ManagementObject CNCB in searcher.Get())
                    {
                        try
                        {
                            if (CNCB["DeviceID"].ToString().IndexOf("CNCB") > 0 && CNCA["DeviceID"].ToString().Substring(17) == CNCB["DeviceID"].ToString().Substring(17))
                            {
                                int startA = CNCA["Caption"].ToString().IndexOf("(COM") + 1;
                                int startB = CNCB["Caption"].ToString().IndexOf("(COM") + 1;
                                int endA = CNCA["Caption"].ToString().IndexOf(")", startA);
                                int endB = CNCB["Caption"].ToString().IndexOf(")", startB);
                                log(CommandSource.VirtualPortPair, CNCA["Caption"].ToString().Substring(startA, endA - startA) + " - " + CNCB["Caption"].ToString().Substring(startB, endB - startB));
                            }
                        }
                        catch (Exception)
                        {
                            throw;
                        }
                    }
                }
            }

            foreach (ManagementObject queryObj in searcher.Get())
            {
                if ((queryObj["Caption"].ToString().IndexOf("(COM") > 0) && (queryObj["Caption"].ToString().IndexOf("com0com") < 0))
                {
                    log(CommandSource.SerialInterface, queryObj["Caption"].ToString());
                }
            }

        }
    }
}
