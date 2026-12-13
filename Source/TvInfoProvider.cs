using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace HTPCInfo
{
    internal static class TvInfoProvider
    {
        private const int MaxDevices = 4;
        private const int MaxClients = 3;

        private sealed class TvCache
        {
            internal bool Connected;
            internal string Description = string.Empty;
            internal string IpAddress = string.Empty;
            internal int ActiveStreams;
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
            snapshot.TvActiveStreams = value.ActiveStreams;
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

                // Wichtig: controller.GetType() liefert beim Remoting-Proxy nur
                // "System.MarshalByRefObject" - dort sind ServerIpAdresses und
                // StreamingClients nicht deklariert. Property-Lookup und Aufruf
                // muessen ueber das Interface TvControl.IController laufen.
                Type controllerType = Type.GetType("TvControl.IController, TvControl");
                if (controllerType == null)
                {
                    controllerType = controller.GetType();
                }

                try
                {
                    object addresses = ReadMember(controllerType, controller, "ServerIpAdresses");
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
                }
                catch
                {
                }

                try
                {
                    object streams = ReadMember(controllerType, controller, "ActiveStreams");
                    if (streams != null)
                    {
                        result.ActiveStreams = Convert.ToInt32(streams);
                    }
                }
                catch
                {
                }

                if (result.Connected)
                {
                    ReadCards(controllerType, controller, result);
                }

                // RTSP-Clients zuerst (sie tragen eine echte IP), danach die
                // Timeshift-Benutzer als Quelle fuer lokale Wiedergabe.
                ReadRtspClients(controllerType, controller, result);
                if (result.Clients.Count == 0)
                {
                    ReadTimeshiftClients(controllerType, controller, result);
                }

                // Der Zaehler neben "TV-Clients" muss die tatsaechlich
                // gelisteten Clients zeigen. IController.ActiveStreams zaehlt
                // nur RTSP-Streams (bei lokaler Wiedergabe 0), und die Zahl der
                // zeitversetzten Karten ist zu klein, sobald eine Karte
                // zusaetzlich aufnimmt oder zwei Benutzer auf einer Karte
                // arbeiten: zwei Clients (Live-TV + Aufnahme) ergaben "1".
                if (result.ActiveStreams < result.Clients.Count)
                {
                    result.ActiveStreams = result.Clients.Count;
                }

                // Letzte Rueckfallebene, wenn gar keine Clients aufgeloest
                // werden konnten: die zeitversetzten Karten zaehlen, damit die
                // Kopfzeile nicht "(0)" zeigt, obwohl ein Stream laeuft.
                if (result.ActiveStreams == 0)
                {
                    int shifting = 0;
                    foreach (TvDeviceStat device in result.Devices)
                    {
                        if (device.TimeShifting)
                        {
                            shifting++;
                        }
                    }
                    result.ActiveStreams = shifting;
                }
            }
            catch
            {
            }
            return result;
        }

        private static void ReadCards(Type controllerType, object controller, TvCache result)
        {
            try
            {
                Type serverType = Type.GetType("TvControl.TvServer, TvControl");
                Type userType = Type.GetType("TvControl.User, TvControl");
                Type userInterface = Type.GetType("TvControl.IUser, TvControl");
                Type cardType = Type.GetType("TvControl.VirtualCard, TvControl");
                if (serverType == null || userType == null || userInterface == null || cardType == null || controllerType == null)
                {
                    return;
                }

                int count = 0;
                try
                {
                    object countValue = ReadMember(controllerType, controller, "Cards");
                    if (countValue != null)
                    {
                        count = Convert.ToInt32(countValue);
                    }
                }
                catch
                {
                }

                Type byRefUser = userInterface.MakeByRefType();
                MethodInfo cardIdMethod = controllerType.GetMethod("CardId", new Type[] { typeof(int) });
                MethodInfo isCardInUse = controllerType.GetMethod("IsCardInUse", new Type[] { typeof(int), byRefUser });
                MethodInfo isTimeShifting = controllerType.GetMethod("IsTimeShifting", new Type[] { byRefUser });
                MethodInfo isRecording = controllerType.GetMethod("IsRecording", new Type[] { byRefUser });
                MethodInfo currentChannel = controllerType.GetMethod("CurrentChannelName", new Type[] { byRefUser });

                object server = Activator.CreateInstance(serverType);
                MethodInfo cardByIndex = serverType.GetMethod("CardByIndex");

                for (int i = 0; i < count && result.Devices.Count < MaxDevices; i++)
                {
                    int cardId = -1;
                    try
                    {
                        if (cardIdMethod != null)
                        {
                            cardId = Convert.ToInt32(cardIdMethod.Invoke(controller, new object[] { i }));
                        }
                    }
                    catch
                    {
                    }

                    object user = Activator.CreateInstance(userType);
                    SetProperty(userType, user, "Name", "HTPCInfo");
                    SetProperty(userType, user, "IsAdmin", true);
                    SetProperty(userType, user, "Priority", (int?)0);
                    // TvServer.CardByIndex ignoriert den Index und liefert eine
                    // VirtualCard, die an User.CardId gebunden ist (TvServer.cs
                    // Z.149-155; VirtualCard liest ihre Properties ueber
                    // User.CardId). Ohne diese Zeile kommt eine leere Karte mit
                    // Id -1, Typ "Analog", leerem Namen und Signal 0/0 zurueck.
                    if (cardId >= 0)
                    {
                        SetProperty(userType, user, "CardId", cardId);
                    }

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

                    TvDeviceStat device = new TvDeviceStat();
                    device.Name = GetString(cardType, card, "Name");
                    if (string.IsNullOrEmpty(device.Name))
                    {
                        device.Name = "Karte " + (i + 1).ToString();
                    }
                    device.Type = FriendlyCardType(GetString(cardType, card, "Type"));
                    device.Enabled = GetBool(cardType, card, "Enabled");
                    device.SignalLevel = GetInt(cardType, card, "SignalLevel");
                    device.SignalQuality = GetInt(cardType, card, "SignalQuality");
                    device.GrabbingEpg = GetBool(cardType, card, "IsGrabbingEpg");

                    // Timeshift/Aufnahme haengen an der Benutzersitzung auf dem
                    // Server, nicht am Kartennamen: IsCardInUse liefert den
                    // tatsaechlich eingetragenen Benutzer, IsTimeShifting und
                    // IsRecording werten genau diesen aus.
                    if (cardId >= 0 && isCardInUse != null)
                    {
                        try
                        {
                            object[] args = new object[] { cardId, null };
                            object inUse = isCardInUse.Invoke(controller, args);
                            object lockedUser = args[1];
                            if (inUse is bool && (bool)inUse && lockedUser != null)
                            {
                                if (isTimeShifting != null)
                                {
                                    object value = isTimeShifting.Invoke(controller, new object[] { lockedUser });
                                    device.TimeShifting = value is bool && (bool)value;
                                }
                                if (isRecording != null)
                                {
                                    object value = isRecording.Invoke(controller, new object[] { lockedUser });
                                    device.Recording = value is bool && (bool)value;
                                }
                                if (currentChannel != null)
                                {
                                    object value = currentChannel.Invoke(controller, new object[] { lockedUser });
                                    device.Channel = value == null ? string.Empty : value.ToString();
                                }
                            }
                        }
                        catch
                        {
                        }
                    }

                    if (!device.TimeShifting)
                    {
                        device.TimeShifting = GetBool(cardType, card, "IsTimeShifting");
                    }
                    if (!device.Recording)
                    {
                        device.Recording = GetBool(cardType, card, "IsRecording");
                    }
                    device.State = BuildState(device.TimeShifting, device.Recording, device.GrabbingEpg);

                    result.Devices.Add(device);
                }
            }
            catch
            {
            }
        }

        // IController.StreamingClients kommt aus RtspStreaming.Clients. Dieser
        // Getter verwirft jeden Client, dessen Streamname sich nicht in der
        // internen Tabelle aufloesen laesst, und listet nur RTSP-Clients:
        // Wiedergabe auf dem Server selbst laeuft ohne RTSP und erscheint dort
        // nie (TVLibrary/Streaming/RtspStreaming.cs, Clients-Getter).
        private static void ReadRtspClients(Type controllerType, object controller, TvCache result)
        {
            try
            {
                object clients = ReadMember(controllerType, controller, "StreamingClients");
                IEnumerable clientList = clients as IEnumerable;
                if (clientList == null)
                {
                    return;
                }
                foreach (object client in clientList)
                {
                    if (client == null)
                    {
                        continue;
                    }
                    Type clientType = client.GetType();
                    TvClientStat stat = new TvClientStat();
                    stat.Stream = GetString(clientType, client, "StreamName");
                    stat.IpAddress = GetString(clientType, client, "IpAdress");
                    stat.Name = GetString(clientType, client, "Description");
                    // RtspClient.Description ist oft leer; ohne Ersatznamen
                    // blendet der Skin die Zeile aus (visible-Pruefung).
                    if (string.IsNullOrEmpty(stat.Name))
                    {
                        stat.Name = !string.IsNullOrEmpty(stat.Stream) ? stat.Stream : stat.IpAddress;
                    }
                    stat.Active = GetBool(clientType, client, "IsActive");
                    result.Clients.Add(stat);
                    if (result.Clients.Count >= MaxClients)
                    {
                        break;
                    }
                }
            }
            catch
            {
            }
        }

        // MediaPortal baut seine Liste "TV-Streams" (TvPlugin/TVHome.cs,
        // OnActiveStreams) aus den Timeshift-Benutzern je Karte, nicht aus den
        // RTSP-Clients. Diese Quelle traegt auch die Wiedergabe auf dem Server
        // selbst, dort gibt es keinen RTSP-Client und damit keine Client-IP.
        private static void ReadTimeshiftClients(Type controllerType, object controller, TvCache result)
        {
            try
            {
                Type userInterface = Type.GetType("TvControl.IUser, TvControl");
                if (controllerType == null || userInterface == null)
                {
                    return;
                }

                Type byRefUser = userInterface.MakeByRefType();
                MethodInfo cardIdMethod = controllerType.GetMethod("CardId", new Type[] { typeof(int) });
                MethodInfo isCardInUse = controllerType.GetMethod("IsCardInUse", new Type[] { typeof(int), byRefUser });
                MethodInfo isTimeShifting = controllerType.GetMethod("IsTimeShifting", new Type[] { byRefUser });
                MethodInfo isRecording = controllerType.GetMethod("IsRecording", new Type[] { byRefUser });
                MethodInfo currentChannel = controllerType.GetMethod("CurrentChannelName", new Type[] { byRefUser });
                if (isCardInUse == null)
                {
                    return;
                }

                int count = 0;
                object countValue = ReadMember(controllerType, controller, "Cards");
                if (countValue != null)
                {
                    count = Convert.ToInt32(countValue);
                }

                for (int i = 0; i < count && result.Clients.Count < MaxClients; i++)
                {
                    int cardId;
                    try
                    {
                        if (cardIdMethod == null)
                        {
                            continue;
                        }
                        cardId = Convert.ToInt32(cardIdMethod.Invoke(controller, new object[] { i }));
                    }
                    catch
                    {
                        continue;
                    }

                    try
                    {
                        object[] args = new object[] { cardId, null };
                        object inUse = isCardInUse.Invoke(controller, args);
                        object user = args[1];
                        if (!(inUse is bool) || !(bool)inUse || user == null)
                        {
                            continue;
                        }

                        bool timeShifting = false;
                        bool recording = false;
                        if (isTimeShifting != null)
                        {
                            object value = isTimeShifting.Invoke(controller, new object[] { user });
                            timeShifting = value is bool && (bool)value;
                        }
                        if (isRecording != null)
                        {
                            object value = isRecording.Invoke(controller, new object[] { user });
                            recording = value is bool && (bool)value;
                        }
                        if (!timeShifting && !recording)
                        {
                            continue;
                        }

                        TvClientStat stat = new TvClientStat();
                        stat.Name = GetString(userInterface, user, "Name");
                        if (string.IsNullOrEmpty(stat.Name))
                        {
                            stat.Name = "MediaPortal";
                        }
                        if (currentChannel != null)
                        {
                            object value = currentChannel.Invoke(controller, new object[] { user });
                            stat.Stream = value == null ? string.Empty : value.ToString();
                        }
                        // Kein RTSP-Client beteiligt: die Wiedergabe laeuft auf
                        // dem Server selbst, eine Client-IP gibt es nicht.
                        stat.IpAddress = "lokal";
                        stat.Active = true;
                        stat.State = BuildState(timeShifting, recording, false);
                        result.Clients.Add(stat);
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }

        // Kurzes Praefix fuer Karten- und Client-Zeilen, damit in der Liste
        // erkennbar ist, was die Karte gerade tut. Reihenfolge wie in der
        // Anzeige: Timeshift, Aufnahme, EPG.
        private static string BuildState(bool timeShifting, bool recording, bool grabbingEpg)
        {
            string state = string.Empty;
            if (timeShifting)
            {
                state += "TV: ";
            }
            if (recording)
            {
                state += "Rec: ";
            }
            if (grabbingEpg)
            {
                state += "EPG: ";
            }
            return state;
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
                case "dvbs2": return "DVB-S2";
                case "dvbt": return "DVB-T";
                case "dvbt2": return "DVB-T2";
                case "dvbc": return "DVB-C";
                case "dvbi":
                case "dvbip": return "DVB-IP";
                case "atsc": return "ATSC";
                case "analog": return "Analog";
                case "radiowebstream": return "Radio Webstream";
                default: return value;
            }
        }

        private static object ReadMember(Type type, object instance, string property)
        {
            PropertyInfo info = type.GetProperty(property);
            if (info == null || info.GetGetMethod() == null)
            {
                return null;
            }
            return info.GetGetMethod().Invoke(instance, null);
        }

        private static string GetString(Type type, object instance, string property)
        {
            try
            {
                PropertyInfo info = type.GetProperty(property);
                if (info == null)
                {
                    return string.Empty;
                }
                object value = info.GetValue(instance, null);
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
                PropertyInfo info = type.GetProperty(property);
                if (info == null)
                {
                    return false;
                }
                object value = info.GetValue(instance, null);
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
                PropertyInfo info = type.GetProperty(property);
                if (info == null)
                {
                    return 0;
                }
                object value = info.GetValue(instance, null);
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
