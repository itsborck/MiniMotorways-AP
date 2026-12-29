using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading;
using MelonLoader;
using MiniMotorwaysAP.Patches;

namespace MiniMotorwaysAP.Archipelago
{
    public static class LocalServer
    {
        private static TcpListener listener;
        private static TcpClient client;
        private static Thread serverThread;

        private static volatile bool running = false;

        private const int Port = 38282;

        private static readonly Queue<string> incoming = new Queue<string>();

        private static readonly Queue<string> outgoing = new Queue<string>();

        private static readonly object sync = new object();

        public static void Start()
        {
            if (running)
                return;

            try
            {
                listener = new TcpListener(IPAddress.Loopback, Port);

                listener.Start();
                running = true;
                serverThread = new Thread(ServerLoop)
                {
                    IsBackground = true
                };
                serverThread.Start();
                MelonLogger.Msg($"[AP SERVER] Listening on 127.0.0.1:{Port}");
            }
            catch (Exception ex)
            {
                MelonLogger.Error("[AP SERVER] " + ex.Message);
            }
        }

        private static void ServerLoop()
        {
            while (running)
            {
                try
                {
                    TcpClient connection = listener.AcceptTcpClient();

                    connection.NoDelay = true;
                    connection.SendTimeout = 2000;

                    lock (sync)
                    {
                        if (!running)
                        {
                            connection.Close();
                            break;
                        }
                        client = connection;
                    }
                    MelonLogger.Msg("[AP SERVER] Python client connected!");

                    using (connection) using (NetworkStream stream = connection.GetStream())
                    {
                        StreamWriter writer = new StreamWriter(stream, System.Text.Encoding.ASCII)
                        {
                            AutoFlush = true,
                            NewLine = "\n"
                        };

                        writer.WriteLine("CONNECTED MiniMotorwaysAP 0.0.7");

                        System.Text.StringBuilder buffer = new System.Text.StringBuilder();

                        while (running)
                        {
                            // Detect disconnection
                            if (connection.Client.Poll(1000, SelectMode.SelectRead) &&
                                connection.Available == 0)
                            {
                                break;
                            }

                            // Receive commands
                            while (stream.DataAvailable)
                            {
                                int value = stream.ReadByte();

                                if (value == -1)
                                    throw new IOException("Client disconnected.");

                                // Ignore carriage returns
                                if (value == 13)
                                    continue;

                                // Newline indicates a complete command
                                if (value == 10)
                                {
                                    string command = buffer.ToString().Trim();

                                    buffer.Length = 0;

                                    Dispatch(command, writer);
                                }
                                else
                                {
                                    buffer.Append((char)value);

                                    if (buffer.Length > 1024)
                                    {
                                        throw new IOException("Command too long.");
                                    }
                                }
                            }

                            // Send outgoing messages
                            while (running)
                            {
                                string message;

                                lock (sync)
                                {
                                    if (outgoing.Count == 0)
                                        break;
                                    message = outgoing.Dequeue();
                                }

                                writer.WriteLine(message);
                            }

                            Thread.Sleep(10);
                        }
                    }
                }
                catch (ThreadAbortException)
                {
                    // Unity is terminating the background thread.
                    throw;
                }
                catch (ObjectDisposedException) when (!running)
                {
                    break;
                }
                catch (SocketException) when (!running)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (running)
                    {
                        MelonLogger.Error("[AP SERVER] " + ex);
                    }
                }
                finally
                {
                    WeeklyRewardManager.Disconnect();
                    bool wasConnected;

                    lock (sync)
                    {
                        wasConnected = client != null;
                        client = null;
                        incoming.Clear();
                        outgoing.Clear();
                    }

                    if (running && wasConnected)
                    {
                        MelonLogger.Msg("[AP SERVER] Client disconnected.");
                    }
                }
            }
        }

        // Handle thread-safe messages immediately, even while the simulation is paused.
        private static void Dispatch(string command, StreamWriter writer)
        {
            if (command.Length == 0)
                return;
            if (command.StartsWith("WEEKLY_", StringComparison.Ordinal))
            {
                HandleWeeklyCommand(command);
                return;
            }
            switch (command.ToUpperInvariant())
            {
            case "PING":
                writer.WriteLine("PONG");
                return;
            case "QUEUE":
                int pending;
                lock (sync) pending = incoming.Count;
                writer.WriteLine($"QUEUE Pending commands: {pending}");
                return;
            }

            // Unity operations must run on the gameplay thread.
            lock (sync)
            {
                if (incoming.Count < 100)
                    incoming.Enqueue(command);
            }
        }

        public static void Update()
        {
            for (int i = 0; i < 10; i++)
            {
                string command;

                lock (sync)
                {
                    if (incoming.Count == 0)
                        return;
                    command = incoming.Dequeue();
                }

                try
                {
                    ProcessCommand(command);
                }
                catch (Exception ex)
                {
                    MelonLogger.Error("[AP SERVER] Processing error: " + ex.ToString());

                    Send("ERROR Command failed");
                }
            }
        }

        private static void HandleWeeklyCommand(string command)
        {
            string[] parts = command.Split([' '], StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
                return;

            int count;

            switch (parts[0])
            {
            case "WEEKLY_BEGIN":

                if (parts.Length != 3 || !int.TryParse(parts[1], out count) || count < 0 ||
                    !System.Text.RegularExpressions.Regex.IsMatch(parts[2], @"^[a-zA-Z0-9_\-]+$"))
                {
                    throw new IOException("Invalid weekly reward session.");
                }

                WeeklyRewardManager.BeginSync(count, parts[2]);
                break;

            case "WEEKLY_SET":

                if (parts.Length != 4 || !int.TryParse(parts[3], out count) || count < 0)
                {
                    throw new IOException("Invalid weekly reward count.");
                }

                WeeklyRewardManager.SetRewards(parts[1], parts[2], count);

                break;

            case "WEEKLY_END":

                WeeklyRewardManager.EndSync();
                break;

            default:

                throw new IOException("Unknown weekly reward command.");
            }
        }
        private static void HandleFiller(string[] parts)
        {
            if (parts.Length != 6)
                return;

            string seed = parts[1];
            string city = parts[3];
            string item = parts[4];

            int index;
            int quantity;

            if (!Regex.IsMatch(seed, "^[a-f0-9]{64}$"))
                return;

            if (!int.TryParse(parts[2], out index) || index < 0)
                return;

            if (!int.TryParse(parts[5], out quantity))
                return;

            switch (item)
            {
            case "Concrete":
                if (quantity != 5 && quantity != 10)
                    return;
                break;

            case "Motorway":
            case "Bridge":
            case "Roundabout":
            case "TrafficLight":
            case "Tunnel":
                if (quantity != 1)
                    return;
                break;
            
            case "RoadShortage":
                if (quantity != 5)
                    return;
                break;
            case "BudgetCuts":
                if (quantity != 1)
                    return;
                break;

            default:
                return;
            }

            if (!GameplayPatch.IsPlaying)
                return;

            if (GameState.CurrentMode != "Normal")
                return;

            if (GameState.CurrentCity != city)
                return;

            if (GameplayPatch.ActiveScoreModel == null)
                return;

            string directory =
                Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE"), ".mini-motorways-ap");

            directory = Path.Combine(directory, "fillers");
            directory = Path.Combine(directory, seed);

            Directory.CreateDirectory(directory);

            string receipt = Path.Combine(directory, index.ToString() + ".txt");

            // Already delivered during this seed.
            if (File.Exists(receipt))
            {
                Send($"FILLER_OK {seed} {index}");
                return;
            }

            bool isTrap =
                item == "RoadShortage" ||
                item == "BudgetCuts";

            if (isTrap)
            {
                if (seed != WeeklyRewardManager.SessionId ||
                    GameState.GetAPMode() != "normal")
                {
                    return;
                }

                // Reserve the receipt before applying a destructive effect.
                // Prevent repeated removal if the connection drops.
                try
                {
                    using (var file = new FileStream(
                        receipt,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None))
                    using (var writer = new StreamWriter(file))
                    {
                        writer.WriteLine($"{city} {item} {quantity}");
                    }
                }
                catch (IOException ex)
                {
                    MelonLogger.Warning(
                        "[AP TRAP] Could not reserve receipt: " + ex.Message
                    );

                    return;
                }

                bool applied = ItemManager.ApplyTrap(item);

                if (!applied)
                {
                    MelonLogger.Warning(
                        $"[AP TRAP] {item} could not be applied. " +
                        $"Skipping to prevent repeated inventory removal."
                    );
                }

                Send($"FILLER_OK {seed} {index}");
                return;
            }

            bool success = ItemManager.GiveItem(item, quantity);

            if (!success)
            {
                MelonLogger.Warning($"[AP FILLER] Could not verify {item} x{quantity}");

                return;
            }

            try
            {
                File.WriteAllText(receipt, $"{city} {item} {quantity}");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[AP FILLER] Failed to save receipt: {ex.Message}");
            }

            MelonLogger.Msg($"[AP FILLER] Received {item} x{quantity} | " + $"{city} | Index: {index}");

            Send($"FILLER_OK {seed} {index}");
        }
        private static void ProcessCommand(string command)
        {
            string[] parts = command.Split([' '], StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
                return;

            switch (parts[0].ToUpperInvariant())
            {
            case "PING":
                Send("PONG");
                break;

            case "APDEATH":
                if (parts.Length != 2)
                    {
                        Send("ERROR Invalid DeathLink command");
                        return;
                    }
                DeathLinkPatch.RequestDeath(parts[1]);
                break;

            case "STATUS":
                Send($"STATUS {GameState.CurrentCity} " + $"{GameState.CurrentMode} " + $"{GameState.CurrentScore} " + $"{GameplayPatch.IsPlaying}");
                break;

            case "FILLER":
                HandleFiller(parts);
                break;

            case "ITEM":
                if (parts.Length != 3)
                {
                    Send("ERROR Usage: ITEM name quantity");
                    return;
                }
                string item = parts[1];

                int quantity;

                if (!int.TryParse(parts[2], out quantity) || quantity < 1 || quantity > 100)
                {
                    Send("ERROR Invalid quantity");
                    return;
                }

                string[] allowedItems = [ "Concrete",   "Motorway",     "Bridge", "Roundabout", "TrafficLight", "Tunnel" ];

                if (Array.IndexOf(allowedItems, item) < 0)
                {
                    Send("ERROR Invalid item");
                    return;
                }

                if (!GameplayPatch.IsPlaying)
                {
                    Send("ERROR No active game");
                    return;
                }
                bool success = ItemManager.GiveItem(item, quantity);

                if (success)
                {
                    Send($"SUCCESS {item} {quantity}");
                }
                else
                {
                    Send($"ERROR Item grant unverified {item}");
                }

                break;

            default:
                Send("ERROR Unknown command");
                break;
            }
        }

        public static void Send(string message)
        {
            lock (sync)
            {
                if (client == null)
                {
                    return;
                }

                if (outgoing.Count >= 500)
                {
                    MelonLogger.Warning("[AP SERVER] Outgoing queue full!");
                    return;
                }

                outgoing.Enqueue(message);
            }
        }

        public static void Stop()
        {
            if (!running)
                return;
            running = false;

            try
            {
                listener?.Stop();
            }
            catch (ObjectDisposedException)
            {
            }

            lock (sync)
            {
                client?.Close();

                incoming.Clear();
                outgoing.Clear();
            }

            if (serverThread != null && serverThread.IsAlive && serverThread != Thread.CurrentThread)
            {
                if (!serverThread.Join(1000))
                {
                    MelonLogger.Warning("[AP SERVER] Server thread shutdown timed out.");
                    return;
                }
            }
            serverThread = null;
            listener = null;
            MelonLogger.Msg("[AP SERVER] Server stopped.");
        }
    }
}