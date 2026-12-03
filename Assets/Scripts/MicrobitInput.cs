using UnityEngine;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Threading;

// Συνδέεται με το micro:bit μέσω της σειριακής θύρας USB, διαβάζει σε ξεχωριστό νήμα τις τιμές του επιταχυνσιόμετρου, τις εξομαλύνει και επανασυνδέεται αυτόματα αν χαθεί η σύνδεση 

public class MicrobitInput : MonoBehaviour
{
    public string portName = "COM3";
    public int baudRate = 115200;
    public float smoothing = 0.15f;
    public float retrySeconds = 1.5f;
    public float silenceTimeout = 2f;

    public Vector3 Acceleration { get; private set; }
    public bool Connected { get; private set; }
    public string ActivePort { get; private set; } = "";

    SerialPort port;
    Thread readThread;
    volatile bool running;
    readonly object sync = new object();
    Vector3 latest;
    long lastDataTicks;
    float openedAt;
    float retryTimer;
    int attempt;

    void Start()
    {
        TryConnect();
    }

    void Update()
    {
        bool open = port != null && port.IsOpen;
        long age = DateTime.UtcNow.Ticks - Interlocked.Read(ref lastDataTicks);
        bool fresh = open && age < (long)(silenceTimeout * TimeSpan.TicksPerSecond);

        if (fresh)
        {
            if (!Connected) Debug.Log("micro:bit connected on " + ActivePort);
            Connected = true;
            Vector3 target;
            lock (sync) target = latest;
            Acceleration = Vector3.Lerp(Acceleration, target, smoothing);
            return;
        }

        if (Connected) Debug.LogWarning("micro:bit stopped sending data.");
        Connected = false;

        if (open && Time.time - openedAt < silenceTimeout) return;
        if (open) ClosePort();

        retryTimer += Time.deltaTime;
        if (retryTimer >= retrySeconds)
        {
            retryTimer = 0f;
            TryConnect();
        }
    }

    void TryConnect()
    {
        var candidates = new List<string> { portName };
        foreach (var name in SerialPort.GetPortNames())
            if (!candidates.Contains(name)) candidates.Add(name);

        string target = candidates[attempt % candidates.Count];
        attempt++;

        try
        {
            port = new SerialPort(target, baudRate)
            {
                ReadTimeout = 50,
                DtrEnable = true,
                RtsEnable = true
            };
            port.Open();
            port.DiscardInBuffer();

            ActivePort = target;
            openedAt = Time.time;
            Interlocked.Exchange(ref lastDataTicks, 0);

            running = true;
            readThread = new Thread(ReadLoop) { IsBackground = true };
            readThread.Start();
        }
        catch (Exception)
        {
            port = null;
        }
    }

    void ReadLoop()
    {
        var line = new StringBuilder();
        while (running)
        {
            try
            {
                int b = port.ReadByte();
                if (b < 0) continue;
                char c = (char)b;

                if (c == '\n' || c == '\r')
                {
                    if (line.Length > 0) Parse(line.ToString());
                    line.Clear();
                }
                else if (line.Length < 64)
                {
                    line.Append(c);
                }
            }
            catch (TimeoutException) { }
            catch (Exception) { break; }
        }
    }

    void Parse(string text)
    {
        var parts = text.Split(',');
        if (parts.Length != 3) return;

        if (float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
            float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) &&
            float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
        {
            lock (sync) latest = new Vector3(x, y, z);
            Interlocked.Exchange(ref lastDataTicks, DateTime.UtcNow.Ticks);
        }
    }

    void ClosePort()
    {
        running = false;
        try
        {
            if (readThread != null && readThread.IsAlive) readThread.Join(200);
            if (port != null && port.IsOpen) port.Close();
        }
        catch (Exception) { }
        port = null;
        readThread = null;
    }

    void OnDestroy() => ClosePort();
    void OnApplicationQuit() => ClosePort();
}