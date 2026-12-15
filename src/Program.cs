using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Web.Script.Serialization;

namespace MetaZero
{
    internal static class Program
    {
        [STAThread] static void Main() { Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new MainForm()); }
    }

    internal sealed class MainForm : Form
    {
        string selected;
        readonly Label fileLabel = new Label();
        readonly CheckedListBox metadataList = new CheckedListBox();
        readonly Label status = new Label();
        readonly Button clean = new Button();
        public MainForm()
        {
            Text = "MetaZero — Limpieza de metadatos"; MinimumSize = new Size(720, 560); Size = new Size(820, 650); StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(245, 247, 250); Font = new Font("Segoe UI", 10F);
            var title = new Label { Text = "MetaZero", Font = new Font("Segoe UI", 24F, FontStyle.Bold), ForeColor = Color.FromArgb(20, 54, 82), AutoSize = true, Location = new Point(28, 20) }; Controls.Add(title);
            var sub = new Label { Text = "Consulta y elimina metadatos de forma segura", AutoSize = true, ForeColor = Color.FromArgb(90, 105, 118), Location = new Point(31, 65) }; Controls.Add(sub);
            var open = new Button { Text = "Seleccionar fichero…", Location = new Point(30, 108), Size = new Size(175, 40) }; open.Click += (s,e) => Pick(); Controls.Add(open);
            fileLabel.Text = "Arrastra aquí un fichero o selecciónalo"; fileLabel.Location = new Point(220, 111); fileLabel.Size = new Size(550, 34); fileLabel.AutoEllipsis = true; fileLabel.AllowDrop = true;
            fileLabel.DragEnter += (s,e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            fileLabel.DragDrop += (s,e) => { var a = (string[])e.Data.GetData(DataFormats.FileDrop); if (a.Length > 0 && File.Exists(a[0])) LoadFile(a[0]); }; Controls.Add(fileLabel);
            var listTitle = new Label { Text = "Metadatos detectados · marca los que quieras eliminar", Location = new Point(30, 162), Size = new Size(510, 25), AutoSize = false, Font = new Font("Segoe UI", 10F, FontStyle.Bold) }; Controls.Add(listTitle);
            var selectAll = new Button { Text = "Seleccionar todo", Location = new Point(550, 158), Size = new Size(125, 31) }; selectAll.Click += (s,e) => SetAll(true); Controls.Add(selectAll);
            var selectNone = new Button { Text = "Deseleccionar", Location = new Point(680, 158), Size = new Size(105, 31) }; selectNone.Click += (s,e) => SetAll(false); Controls.Add(selectNone);
            metadataList.Location = new Point(30, 198); metadataList.Size = new Size(755, 300); metadataList.CheckOnClick = true; metadataList.IntegralHeight = false; metadataList.Font = new Font("Segoe UI", 9.5F); metadataList.HorizontalScrollbar = true; Controls.Add(metadataList);
            status.Location = new Point(30, 502); status.Size = new Size(755, 23); status.AutoEllipsis = true; status.ForeColor = Color.FromArgb(90,105,118); Controls.Add(status);
            clean.Text = "Crear copia sin metadatos"; clean.Location = new Point(30, 530); clean.Size = new Size(230, 44); clean.Enabled = false; clean.BackColor = Color.FromArgb(24, 111, 152); clean.ForeColor = Color.White; clean.FlatStyle = FlatStyle.Flat; clean.Click += (s,e) => CleanFile(); Controls.Add(clean);
            var note = new Label { Text = "El original nunca se modifica. Incluye JPEG, PNG, WebP, PDF y documentos Office (DOC/DOCX, XLS/XLSX, PPT/PPTX).", Location = new Point(275, 532), Size = new Size(490, 48), ForeColor = Color.FromArgb(90,105,118) }; Controls.Add(note);
        }
        void Pick() { using (var d = new OpenFileDialog { Title = "Seleccionar fichero", Filter = "Todos los ficheros|*.*" }) if (d.ShowDialog() == DialogResult.OK) LoadFile(d.FileName); }
        void SetAll(bool value) { for (int i=0;i<metadataList.Items.Count;i++) metadataList.SetItemChecked(i,value); }
        void LoadFile(string path)
        {
            selected = path; fileLabel.Text = path; metadataList.Items.Clear(); status.Text = "Leyendo metadatos…"; clean.Enabled = false;
            try {
                if (!Metadata.Supported(path)) { status.Text = "Formato no compatible o falta ExifTool; limpieza no disponible."; return; }
                var f=new FileInfo(path); status.Text=f.Name+" · "+f.Length.ToString("N0")+" bytes · "+f.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss");
                var tags=Metadata.ReadTags(path);
                foreach(var tag in tags) metadataList.Items.Add(tag,true);
                if(tags.Count==0) status.Text += " · No se detectaron metadatos para eliminar.";
                if(Path.GetExtension(path).Equals(".pdf",StringComparison.OrdinalIgnoreCase)) status.Text += " · PDF: revisiones anteriores podrían conservar datos.";
                clean.Enabled=tags.Count>0;
            } catch(Exception ex) { status.Text="No se pudieron leer los metadatos: "+ex.Message; }
        }
        void CleanFile()
        {
            using (var d = new SaveFileDialog { FileName = Path.GetFileNameWithoutExtension(selected) + "_limpio" + Path.GetExtension(selected), InitialDirectory = Path.GetDirectoryName(selected), Filter = "Todos los ficheros|*.*", OverwritePrompt = true })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                try { var chosen=metadataList.CheckedItems.Cast<MetadataTag>().ToList(); if(chosen.Count==0){MessageBox.Show("Marca al menos un metadato que quieras eliminar.","MetaZero",MessageBoxButtons.OK,MessageBoxIcon.Information);return;} Metadata.Sanitize(selected, d.FileName, chosen); MessageBox.Show("Copia creada con los metadatos seleccionados eliminados. El original se ha conservado.", "MetaZero", MessageBoxButtons.OK, MessageBoxIcon.Information); LoadFile(d.FileName); }
                catch (Exception ex) { if (File.Exists(d.FileName)) File.Delete(d.FileName); MessageBox.Show("No se pudo limpiar el fichero:\r\n" + ex.Message, "MetaZero", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }
    }

    internal static class Metadata
    {
        static string Ext(string p) { return Path.GetExtension(p).ToLowerInvariant(); }
        static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".pdf", ".doc", ".xls", ".ppt", ".docx", ".xlsx", ".pptx" };
        static HashSet<string> writableTags;
        public static bool Supported(string p) { return SupportedExtensions.Contains(Ext(p)) && File.Exists(ExifTool); }
        static string ExifTool { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools", "exiftool", "exiftool.exe"); } }
        public static List<MetadataTag> ReadTags(string p)
        {
            string json=RunExifTool(new[]{"-j","-G1","-s","-a"},p);
            var serializer=new JavaScriptSerializer(); serializer.MaxJsonLength=16*1024*1024;
            var rows=serializer.DeserializeObject(json) as object[]; var result=new List<MetadataTag>(); if(rows==null||rows.Length==0)return result;
            var dict=rows[0] as Dictionary<string,object>; if(dict==null)return result;
            var writable=GetWritableTags();
            foreach(var pair in dict) {
                if(pair.Key=="SourceFile"||pair.Key=="FileName"||pair.Key=="Directory"||pair.Key=="FileSize")continue;
                int colon=pair.Key.IndexOf(':'); if(colon<1||colon==pair.Key.Length-1)continue;
                string group=pair.Key.Substring(0,colon), tag=pair.Key.Substring(colon+1);
                if(!Regex.IsMatch(group,"^[A-Za-z0-9_-]+$")||!Regex.IsMatch(tag,"^[A-Za-z0-9_-]+$")||!writable.Contains(tag))continue;
                string value=FormatValue(pair.Value); result.Add(new MetadataTag(group,tag,value));
            }
            return result.OrderBy(x=>x.Group,StringComparer.OrdinalIgnoreCase).ThenBy(x=>x.Tag,StringComparer.OrdinalIgnoreCase).ToList();
        }
        static HashSet<string> GetWritableTags()
        {
            if(writableTags!=null)return writableTags;
            string text=RunExifTool(new[]{"-listw","-s"},null);
            var words=Regex.Split(text,"\\s+").Where(x=>!String.IsNullOrWhiteSpace(x)).ToList();
            writableTags=new HashSet<string>(words.Skip(2),StringComparer.OrdinalIgnoreCase); return writableTags;
        }
        static string FormatValue(object value)
        {
            if(value==null)return "(vacío)";
            var list=value as object[]; if(list!=null)return String.Join("; ",list.Select(FormatValue));
            string s=Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture); if(String.IsNullOrWhiteSpace(s))return "(vacío)";
            return s.Length>140?s.Substring(0,137)+"…":s;
        }
        public static void Sanitize(string input,string output,IList<MetadataTag> tags)
        {
            if(String.Equals(Path.GetFullPath(input),Path.GetFullPath(output),StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Elige un destino distinto del original.");
            if (!Supported(input)) throw new NotSupportedException("Formato no compatible o falta ExifTool en tools\\exiftool.");
            if(tags==null||tags.Count==0)throw new InvalidOperationException("Selecciona al menos un metadato para eliminar.");
            var temp = Path.Combine(Path.GetDirectoryName(output),Path.GetFileNameWithoutExtension(output)+".metazero-"+Guid.NewGuid().ToString("N")+Path.GetExtension(input));
            try { var args=new List<string>{"-o",temp}; args.AddRange(tags.Select(t=>"-"+t.Group+":"+t.Tag+"=")); RunExifTool(args,input); if (!File.Exists(temp)) throw new IOException("ExifTool no generó el fichero limpio."); if(File.Exists(output))File.Delete(output); File.Move(temp, output); }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        static string QuoteArg(string value)
        {
            var b=new StringBuilder("\""); int slashes=0;
            foreach(char c in value) { if(c=='\\'){slashes++;continue;} if(c=='\"'){b.Append('\\',slashes*2+1).Append('\"');slashes=0;continue;} if(slashes>0){b.Append('\\',slashes);slashes=0;} b.Append(c); }
            if(slashes>0)b.Append('\\',slashes*2); return b.Append('"').ToString();
        }
        static string RunExifTool(IEnumerable<string> arguments,string input)
        {
            var args=String.Join(" ",arguments.Select(QuoteArg))+(input==null?"":" -- "+QuoteArg(input));
            var psi = new System.Diagnostics.ProcessStartInfo { FileName = ExifTool, Arguments = args, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory };
            using (var proc = System.Diagnostics.Process.Start(psi)) { string stdout=proc.StandardOutput.ReadToEnd(); string stderr=proc.StandardError.ReadToEnd(); proc.WaitForExit(); if(proc.ExitCode!=0) throw new IOException(String.IsNullOrWhiteSpace(stderr) ? "ExifTool devolvió el código " + proc.ExitCode : stderr); return String.IsNullOrWhiteSpace(stdout) ? stderr : stdout; }
        }
    }

    internal sealed class MetadataTag
    {
        public readonly string Group,Tag,Value;
        public MetadataTag(string group,string tag,string value){Group=group;Tag=tag;Value=value;}
        public override string ToString(){return "["+Group+"] "+Tag+"  —  "+Value;}
    }
}
