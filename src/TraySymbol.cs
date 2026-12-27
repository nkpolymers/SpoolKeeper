using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace Filamentbestand
{
    /// <summary>
    /// Das Symbol neben der Uhr. Es vertritt im Small Mode den Knopf in der Taskleiste: Ein Klick holt die Leiste nach
    /// vorn, ein Doppelklick öffnet das große Fenster, ein Rechtsklick zeigt das Menü.
    /// </summary>
    sealed class TraySymbol : IDisposable
    {
        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr fenster);

        readonly Window leiste;
        readonly ContextMenu menue;
        readonly Forms.NotifyIcon symbol;

        public TraySymbol(Window leiste, ContextMenu menue, Action gross)
        {
            this.leiste = leiste;
            this.menue = menue;
            menue.Placement = PlacementMode.MousePoint;
            symbol = new Forms.NotifyIcon { Text = "SpoolKeeper" };
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                symbol.Icon = new System.Drawing.Icon(s, Forms.SystemInformation.SmallIconSize);
            symbol.MouseClick += (s, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left) Spaeter(HoleVor);
                else if (e.Button == Forms.MouseButtons.Right) Spaeter(ZeigeMenue);
            };
            symbol.MouseDoubleClick += (s, e) => { if (e.Button == Forms.MouseButtons.Left) Spaeter(gross); };
        }

        public bool Sichtbar { set { symbol.Visible = value; } }

        /// <summary>
        /// Über den Dispatcher, damit Fehler in der üblichen Meldung landen. Das Symbol bleibt auch bei offenem Dialog
        /// anklickbar; dann kommt nur dieser nach vorn, denn ein Fensterwechsel würde ihn verschwinden lassen.
        /// </summary>
        void Spaeter(Action aktion)
        {
            leiste.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!leiste.IsVisible) return;
                if (IsWindowEnabled(new WindowInteropHelper(leiste).Handle)) { aktion(); return; }
                var dialog = Application.Current.Windows.OfType<Dialog>().LastOrDefault(d => d.IsVisible && IsWindowEnabled(new WindowInteropHelper(d).Handle));
                if (dialog != null) dialog.Activate();
            }));
        }

        void HoleVor()
        {
            if (leiste.WindowState == WindowState.Minimized) leiste.WindowState = WindowState.Normal;
            leiste.Activate();
        }

        void ZeigeMenue()
        {
            // Erst die Leiste nach vorn: Nur aus dem Vordergrund heraus geht das Menü bei einem Klick daneben wieder zu.
            HoleVor();
            menue.IsOpen = true;
        }

        public void Dispose()
        {
            menue.IsOpen = false;
            symbol.Visible = false;
            symbol.Dispose();
        }
    }
}