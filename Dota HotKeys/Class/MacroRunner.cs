using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Dota_HotKeys.Class
{
    /// <summary>
    /// Los macros que ya tenia el programa: compra rapida con envio, y el script de
    /// Invoker. Lanzan varias acciones con una sola tecla, y eso lo prohibe el
    /// acuerdo de Steam (seccion 4.C): vienen encendidos, como siempre, pero se
    /// pueden apagar del todo en la pagina del heroe.
    /// </summary>
    public sealed class MacroRunner : IDisposable
    {
        private const string Group = "Macro.";

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyboardInput { public ushort Key, Scan; public uint Flags, Time; public IntPtr Extra; }

        // Igual de grande que la union de Windows, cuyo miembro mayor es el del raton.
        [StructLayout(LayoutKind.Sequential)]
        private struct Input { public uint Type; public KeyboardInput Keyboard; public uint Padding1, Padding2; }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint count, Input[] inputs, int size);
        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint code, uint mapType);

        private const uint KeyUp = 2, ScanCode = 8, Extended = 1;

        private readonly AppSettings _settings;
        private readonly HotkeyManager _hotkeys;
        private readonly string _folder;
        private Process _script;

        public MacroRunner(AppSettings settings, HotkeyManager hotkeys, string macroFolder)
        {
            _settings = settings;
            _hotkeys = hotkeys;
            _folder = macroFolder;
        }

        public bool Running { get; private set; }

        private string InvokerFolder { get { return Path.Combine(_folder, "Invoker"); } }
        private string InvokerExe { get { return Path.Combine(InvokerFolder, "Invoker_Script.exe"); } }

        public bool HasScript(HeroInfo hero)
        {
            return hero != null && hero.Name == "Invoker" && File.Exists(InvokerExe);
        }

        /// <summary>Arranca los macros del heroe. Devuelve null o el motivo del fallo.</summary>
        public string Start(HeroInfo hero)
        {
            if (!_settings.MacrosEnabled)
                return Txt.Get("Los macros están apagados.", "Macros are off.");
            Stop();
            if (!_settings.AutoDelivery && !HasScript(hero))
                return Txt.Get("Nada que arrancar: enciende Auto Delivery. Este héroe no tiene macro propio.",
                               "Nothing to start: turn on Auto Delivery. This hero has no macro of its own.");

            if (_settings.AutoDelivery)
            {
                string error = BindDelivery();
                if (error != null)
                    return error;
            }
            if (HasScript(hero))
            {
                try
                {
                    File.WriteAllText(Path.Combine(InvokerFolder, "Config.ini"), InvokerConfig(_settings), Encoding.Unicode);
                    _script = Process.Start(new ProcessStartInfo(InvokerExe) { WorkingDirectory = InvokerFolder, UseShellExecute = false });
                }
                catch (Exception ex)
                {
                    Stop();
                    return ex.Message;
                }
            }
            Running = true;
            return null;
        }

        private string BindDelivery()
        {
            Hotkey buy, deliver;
            if (!HotkeyText.TryParse(_settings.Key(19), out buy) || !HotkeyText.TryParse(_settings.Key(18), out deliver))
                return Txt.Get("Falta la tecla de compra rápida o la de enviar objetos.", "Quickbuy or deliver-items key is missing.");
            Hotkey trigger = new Hotkey(true, buy.Alt, buy.Shift, buy.Key);
            return _hotkeys.Bind(Group + "Delivery", trigger.ToString(), () => Deliver(buy.Key, deliver.Key));
        }

        private static async void Deliver(Keys buy, Keys deliver)
        {
            // Ctrl sigue pulsado: hay que soltarlo o Dota veria Ctrl+F5.
            Send(Keys.LControlKey, true);
            Tap(buy);
            await Task.Delay(500);
            Tap(deliver);
        }

        private static void Tap(Keys key)
        {
            Send(key, false);
            Send(key, true);
        }

        private static void Send(Keys key, bool up)
        {
            ushort scan = (ushort)MapVirtualKey((uint)key, 0);
            bool extended = key >= Keys.PageUp && key <= Keys.Down || key == Keys.Insert || key == Keys.Delete;
            Input input = new Input { Type = 1 };
            input.Keyboard.Scan = scan;
            input.Keyboard.Flags = ScanCode | (up ? KeyUp : 0) | (extended ? Extended : 0);
            SendInput(1, new[] { input }, Marshal.SizeOf(typeof(Input)));
        }

        /// <summary>Teclas de los seis objetos, en el formato que lee el script.</summary>
        public static string InvokerConfig(AppSettings settings)
        {
            StringBuilder first = new StringBuilder("[Keys]\r\n");
            StringBuilder second = new StringBuilder("\r\n[Keys2]\r\n");
            for (int i = 1; i <= 6; i++)
            {
                string[] parts = settings.Key(6 + i).Split('+');
                first.Append("item").Append(i).Append('=').Append(parts[0].Trim()).Append("\r\n");
                second.Append("item").Append(i).Append('=').Append(parts.Length > 1 ? parts[1].Trim() : "").Append("\r\n");
            }
            return first.ToString() + second;
        }

        public void Stop()
        {
            _hotkeys.UnbindGroup(Group);
            Process script = _script;
            _script = null;
            Running = false;
            if (script == null)
                return;
            using (script)
            {
                try
                {
                    if (!script.HasExited)
                        script.Kill();
                }
                catch (Exception ex)
                {
                    AppLog.Error("Invoker_Script", ex);
                }
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
