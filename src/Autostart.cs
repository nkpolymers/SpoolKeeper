using System;
using Microsoft.Win32;

namespace Filamentbestand
{
    /// <summary>
    /// Start mit Windows für den angemeldeten Benutzer. Es gilt immer der tatsächliche Eintrag in Windows, nicht eine
    /// eigene Merkdatei: Wer SpoolKeeper im Task-Manager abschaltet, sieht den Schalter hier ebenfalls auf aus.
    /// </summary>
    public class Autostart
    {
        const string Liste = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Freigabe = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

        readonly string name, befehl;

        public Autostart(string name, string befehl)
        {
            this.name = name;
            this.befehl = befehl;
        }

        static object Lies(string pfad, string name)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(pfad)) return k == null ? null : k.GetValue(name);
        }

        public bool An
        {
            get
            {
                if (Lies(Liste, name) == null) return false;
                var f = Lies(Freigabe, name) as byte[];
                return f == null || f.Length == 0 || (f[0] & 1) == 0; // ungerade = im Task-Manager abgeschaltet
            }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(Liste))
                {
                    if (value) k.SetValue(name, befehl);
                    else k.DeleteValue(name, false);
                }
                using (var k = Registry.CurrentUser.OpenSubKey(Freigabe, true))
                    if (k != null) k.DeleteValue(name, false);
            }
        }

        /// <summary>Wurde die EXE verschoben, zeigt der Eintrag nach dem nächsten Start wieder auf den richtigen Ort.</summary>
        public void Auffrischen()
        {
            try { if (An && !befehl.Equals(Lies(Liste, name))) An = true; }
            catch (Exception ex) { if (!Verweigert(ex)) throw; } // dann bleibt der alte Eintrag stehen
        }

        public static bool Verweigert(Exception ex)
        {
            return ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is System.IO.IOException;
        }
    }
}