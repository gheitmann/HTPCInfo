using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace HTPCInfo
{
    internal static class TvInfoProvider
    {
        private sealed class TvCache
        {
            internal bool Connected;
            internal string Description = string.Empty;
            internal string IpAddress = string.Empty;
            internal List<TvDeviceStat> Devices = new List<TvDeviceStat>();
            internal List<TvClientStat> Clients = new List<TvClientStat>();
            internal string ClientState = "Disconnected";
        }

        private static readonly object CacheLock = new object();
        private static TvCache cache;
        private static DateTime cacheTime = DateTime.MinValue;

        internal static void Read(SystemSnapshot snapshot)
        {
            TvCache value;
            lock (CacheLock)
            {
                if (cache == null || (DateTime.UtcNow - cacheTime).TotalSeconds > 10)
                {
                    cache = Build();
                    cacheTime = DateTime.UtcNow;
                }
                value = cache;
            }

            snapshot.TvServerConnected = value.Connected;
            snapshot.TvServerDescription = value.Description;
            snapshot.TvServerIpAddress = value.IpAddress;
            snapshot.TvClientConnectionState = value.ClientState;
            snapshot.TvDevices = value.Devices;
            snapshot.TvClients = value.Clients;
        }

        private static TvCache Build()
        {
            TvCache result = new TvCache();
            try
            {
                Type remoteType = Type.GetType("TvControl.RemoteControl, TvControl");
                if (remoteType == null)
                {
                    return result;
                }

                object connected = remoteType.GetProperty("IsConnected", BindingFlags.Public | BindingFlags.Static).GetValue(null, null);
                result.Connected = connected is bool && (bool)connected;
                object host = remoteType.GetProperty("HostName", BindingFlags.Public | BindingFlags.Static).GetValue(null, null);
                result.Description = host == null ? string.Empty : host.ToString();
                result.ClientState = result.Connected ? "Connected" : "Disconnected";

                object controller = remoteType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static).GetValue(null, null);
                if (controller == null)
                {
                    return result;
                }
                Type controllerType = controller.GetType();
                object addresses = controllerType.GetProperty("ServerIpAdresses").GetValue(controller, null);
                IEnumerable addressList = addresses as IEnumerable;
                if (addressList != null)
                {
                    foreach (object address in addressList)
                    {
                        if (address != null)
                        {
                            result.IpAddress = address.ToString();
                            break;
                        }
                    }
                }

                object clients = controllerType.GetProperty("StreamingClients").GetValue(controller, null);
                IEnumerable clientList = clients as IEnumerable;
                if (clientList != null)
                {
                    foreach (object client in clientList)
                    {
                        if (client == null)
                        {
                            continue;
                        }
                        Type clientType = client.GetType();
                        TvClientStat stat = new TvClientStat();
                        stat.Name = GetString(clientType, client, "Description");
                        stat.IpAddress = GetString(clientType, client, "IpAdress");
                        stat.Active = GetBool(clientType, client, "IsActive");
                        stat.Stream = GetString(clientType, client, "StreamName");
                        result.Clients.Add(stat);
                        if (result.Clients.Count >= 3)
                        {
                            break;
                        }
                    }
                }

                if (result.Connected)
                {
                    ReadCards(result);
                }
            }
            catch
            {
            }
            return result;
        }

        private static void ReadCards(TvCache result)
        {
            try
            {
                Type serverType = Type.GetType("TvControl.TvServer, TvControl");
                Type userType = Type.GetType("TvControl.User, TvControl");
                if (serverType == null || userType == null)
                {
                    return;
                }

                object server = Activator.CreateInstance(serverType);
                object user = Activator.CreateInstance(userType);
                SetProperty(userType, user, "Name", "HTPCInfo");
                SetProperty(userType, user, "IsAdmin", true);
                SetProperty(userType, user, "Priority", (int?)0);

                int count = 0;
                object countValue = serverType.GetProperty("Count").GetValue(server, null);
                if (countValue != null)
                {
                    count = Convert.ToInt32(countValue);
                }

                MethodInfo cardByIndex = serverType.GetMethod("CardByIndex");
                for (int i = 0; i < count && result.Devices.Count < 4; i++)
                {
                    object card = null;
                    try
                    {
                        card = cardByIndex.Invoke(server, new object[] { user, i });
                    }
                    catch
                    {
                        continue;
                    }
                    if (card == null)
                    {
                        continue;
                    }
                    Type cardType = card.GetType();
                    TvDeviceStat device = new TvDeviceStat();
                    device.Name = GetString(cardType, card, "Name");
                    device.Type = FriendlyCardType(GetString(cardType, card, "Type"));
                    device.Enabled = GetBool(cardType, card, "Enabled");
                    device.SignalLevel = GetInt(cardType, card, "SignalLevel");
                    device.SignalQuality = GetInt(cardType, card, "SignalQuality");
                    device.Recording = GetBool(cardType, card, "IsRecording");
                    device.TimeShifting = GetBool(cardType, card, "IsTimeShifting");
                    device.GrabbingEpg = GetBool(cardType, card, "IsGrabbingEpg");
                    result.Devices.Add(device);
                }
            }
            catch
            {
            }
        }

        private static string FriendlyCardType(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            switch (value.ToLowerInvariant())
            {
                case "dvbs": return "DVB-S";
                case "dvbt": return "DVB-T";
                case "dvbc": return "DVB-C";
                case "dvbi":
                case "dvbip": return "DVB-IP";
                case "atsc": return "ATSC";
                case "analog": return "Analog";
                case "radiowebstream": return "Radio Webstream";
                default: return value;
            }
        }

        private static string GetString(Type type, object instance, string property)
        {
            try
            {
                object value = type.GetProperty(property).GetValue(instance, null);
                return value == null ? string.Empty : value.ToString();
            }
            catch
            {
                return string.Empty;
            }
        }

        private static bool GetBool(Type type, object instance, string property)
        {
            try
            {
                object value = type.GetProperty(property).GetValue(instance, null);
                return value is bool && (bool)value;
            }
            catch
            {
                return false;
            }
        }

        private static int GetInt(Type type, object instance, string property)
        {
            try
            {
                object value = type.GetProperty(property).GetValue(instance, null);
                return value == null ? 0 : Convert.ToInt32(value);
            }
            catch
            {
                return 0;
            }
        }

        private static void SetProperty(Type type, object instance, string property, object value)
        {
            try
            {
                PropertyInfo info = type.GetProperty(property);
                if (info != null && info.CanWrite)
                {
                    info.SetValue(instance, value, null);
                }
            }
            catch
            {
            }
        }
    }
}
