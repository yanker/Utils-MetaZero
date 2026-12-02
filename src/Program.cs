using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows.Forms;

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
        readonly TextBox details = new TextBox();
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
            details.Location = new Point(30, 165); details.Size = new Size(740, 350); details.Multiline = true; details.ReadOnly = true; details.ScrollBars = ScrollBars.Vertical; details.Font = new Font("Consolas", 10F); details.BackColor = Color.White; Controls.Add(details);
            clean.Text = "Crear copia sin metadatos"; clean.Location = new Point(30, 530); clean.Size = new Size(230, 44); clean.Enabled = false; clean.BackColor = Color.FromArgb(24, 111, 152); clean.ForeColor = Color.White; clean.FlatStyle = FlatStyle.Flat; clean.Click += (s,e) => CleanFile(); Controls.Add(clean);
            var note = new Label { Text = "El original nunca se modifica. Incluye JPEG, PNG, WebP, PDF y documentos Office (DOC/DOCX, XLS/XLSX, PPT/PPTX).", Location = new Point(275, 532), Size = new Size(490, 48), ForeColor = Color.FromArgb(90,105,118) }; Controls.Add(note);
        }
        void Pick() { using (var d = new OpenFileDialog { Title = "Seleccionar fichero", Filter = "Todos los ficheros|*.*" }) if (d.ShowDialog() == DialogResult.OK) LoadFile(d.FileName); }
        void LoadFile(string path) { selected = path; fileLabel.Text = path; details.Text = Metadata.Read(path); clean.Enabled = Metadata.Supported(path); }
        void CleanFile()
        {
            using (var d = new SaveFileDialog { FileName = Path.GetFileNameWithoutExtension(selected) + "_limpio" + Path.GetExtension(selected), InitialDirectory = Path.GetDirectoryName(selected), Filter = "Todos los ficheros|*.*", OverwritePrompt = true })
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                try { Metadata.Sanitize(selected, d.FileName); MessageBox.Show("Copia limpia creada. El fichero original se ha conservado.", "MetaZero", MessageBoxButtons.OK, MessageBoxIcon.Information); LoadFile(d.FileName); }
                catch (Exception ex) { if (File.Exists(d.FileName)) File.Delete(d.FileName); MessageBox.Show("No se pudo limpiar el fichero:\r\n" + ex.Message, "MetaZero", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }
    }

    internal static class Metadata
    {
        static string Ext(string p) { return Path.GetExtension(p).ToLowerInvariant(); }
        static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".pdf", ".doc", ".xls", ".ppt", ".docx", ".xlsx", ".pptx" };
        public static bool Supported(string p) { return SupportedExtensions.Contains(Ext(p)) && File.Exists(ExifTool); }
        static string ExifTool { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools", "exiftool", "exiftool.exe"); } }
        public static string Read(string p)
        {
            var f = new FileInfo(p); var sb = new StringBuilder(); sb.AppendLine("INFORMACIÓN DEL FICHERO"); sb.AppendLine("Nombre: " + f.Name); sb.AppendLine("Tipo: " + (f.Extension == "" ? "Sin extensión" : f.Extension)); sb.AppendLine("Tamaño: " + f.Length.ToString("N0") + " bytes"); sb.AppendLine("Creado: " + f.CreationTime.ToString("yyyy-MM-dd HH:mm:ss")); sb.AppendLine("Modificado: " + f.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss")); sb.AppendLine("\r\nMETADATOS DETECTADOS");
            if (SupportedExtensions.Contains(Ext(p)) && File.Exists(ExifTool)) { try { sb.AppendLine(RunExifTool("-a -G1 -s", p)); } catch (Exception ex) { sb.AppendLine("No se pudieron leer todos los metadatos: " + ex.Message); } if (Ext(p)==".pdf") sb.AppendLine("\r\nAviso PDF: la limpieza de metadatos no garantiza el borrado irrecuperable de revisiones anteriores incrustadas."); return sb.ToString(); }
            try {
                if (Ext(p)==".jpg" || Ext(p)==".jpeg") { var b=File.ReadAllBytes(p); bool found=false; for(int i=2;i+4<b.Length;i++){ if(b[i]!=0xFF) continue; int m=b[i+1]; if(m==0xDA||m==0xD9) break; int n=(b[i+2]<<8)|b[i+3]; if(n<2||i+2+n>b.Length) break; if(m==0xE1){ sb.AppendLine("Segmento APP1 (EXIF/XMP): presente, " + n + " bytes"); found=true; } i+=1+n; } if(!found) sb.AppendLine("No se detectaron segmentos EXIF/XMP APP1."); }
                else if(Ext(p)==".png") { using(var fs=File.OpenRead(p)){ fs.Position=8; byte[] h=new byte[8]; while(fs.Read(h,0,8)==8){uint n=ReadU32(h,0); string t=Encoding.ASCII.GetString(h,4,4); if(t=="tEXt"||t=="zTXt"||t=="iTXt") sb.AppendLine(t+" (texto): "+n+" bytes"); if(n>64*1024*1024||t=="IEND")break; fs.Seek(n+4,SeekOrigin.Current); } } sb.AppendLine("Los bloques de texto XMP/EXIF se eliminan al crear la copia limpia."); }
                else if(new[]{".docx",".xlsx",".pptx"}.Contains(Ext(p))) { using(var z=ZipFile.OpenRead(p)){foreach(var e in z.Entries.Where(x=>x.FullName.StartsWith("docProps/",StringComparison.OrdinalIgnoreCase))) sb.AppendLine("Propiedad Office: "+e.FullName+" ("+e.Length+" bytes)");} }
                else sb.AppendLine("Este formato solo muestra propiedades básicas de Windows; limpieza no disponible.");
            } catch(Exception ex){sb.AppendLine("No se pudieron leer todos los metadatos: "+ex.Message);}
            if(!Supported(p)) sb.AppendLine("\r\nFormato no compatible o falta la herramienta integrada ExifTool. El original permanece intacto."); return sb.ToString();
        }
        static uint ReadU32(byte[] b,int i){return ((uint)b[i]<<24)|((uint)b[i+1]<<16)|((uint)b[i+2]<<8)|b[i+3];}
        public static void Sanitize(string input,string output)
        {
            if(String.Equals(Path.GetFullPath(input),Path.GetFullPath(output),StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Elige un destino distinto del original.");
            if (!Supported(input)) throw new NotSupportedException("Formato no compatible o falta ExifTool en tools\\exiftool.");
            var temp = output + ".metazero-tmp";
            try { RunExifTool("-all= -o", temp, input); if (!File.Exists(temp)) throw new IOException("ExifTool no generó el fichero limpio."); File.Move(temp, output); }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        static string QuoteArg(string value) { return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }
        static string RunExifTool(string options, string path) { return RunExifTool(options, null, path); }
        static string RunExifTool(string options, string output, string input)
        {
            var args = options + (output == null ? "" : " " + QuoteArg(output)) + " -- " + QuoteArg(input);
            var psi = new System.Diagnostics.ProcessStartInfo { FileName = ExifTool, Arguments = args, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory };
            using (var proc = System.Diagnostics.Process.Start(psi)) { string stdout=proc.StandardOutput.ReadToEnd(); string stderr=proc.StandardError.ReadToEnd(); proc.WaitForExit(); if(proc.ExitCode!=0) throw new IOException(String.IsNullOrWhiteSpace(stderr) ? "ExifTool devolvió el código " + proc.ExitCode : stderr); return String.IsNullOrWhiteSpace(stdout) ? stderr : stdout; }
        }
        static void CleanJpeg(string src,string dst)
        {
            byte[] b=File.ReadAllBytes(src); using(var o=File.Create(dst)){o.Write(b,0,2); int i=2; while(i<b.Length){ if(b[i]!=255){o.Write(b,i,b.Length-i);break;} int start=i; while(i<b.Length&&b[i]==255)i++; if(i>=b.Length)break; int m=b[i++]; if(m==0xDA){o.Write(b,start,b.Length-start);break;} if(m==0xD9){o.Write(b,start,b.Length-start);break;} if(m==0x01||(m>=0xD0&&m<=0xD7)){o.Write(b,start,i-start);continue;} if(i+1>=b.Length)break; int n=b[i]*256+b[i+1]; if(n<2||i+n>b.Length)throw new InvalidDataException("JPEG dañado o segmento inválido."); bool metadata=m==0xE1||m==0xED; if(!metadata)o.Write(b,start,n+2); i+=n; } }
        }
        static void CleanPng(string src,string dst)
        {
            using(var i=File.OpenRead(src))using(var o=File.Create(dst)){byte[] sig=new byte[8];i.Read(sig,0,8);o.Write(sig,0,8);byte[] h=new byte[8];while(i.Read(h,0,8)==8){uint n=ReadU32(h,0);string t=Encoding.ASCII.GetString(h,4,4);if(n>128*1024*1024)throw new InvalidDataException("Bloque PNG demasiado grande.");byte[] data=new byte[n];ReadExact(i,data);byte[] crc=new byte[4];ReadExact(i,crc);bool text=t=="tEXt"||t=="zTXt"||t=="iTXt";if(!text){o.Write(h,0,8);o.Write(data,0,data.Length);o.Write(crc,0,4);}if(t=="IEND")break;}}
        }
        static void ReadExact(Stream s,byte[] b){int k=0;while(k<b.Length){int n=s.Read(b,k,b.Length-k);if(n==0)throw new EndOfStreamException();k+=n;}}
        static void CleanOffice(string src,string dst){using(var input=ZipFile.OpenRead(src))using(var output=ZipFile.Open(dst,ZipArchiveMode.Create)){foreach(var e in input.Entries){if(e.FullName.StartsWith("docProps/",StringComparison.OrdinalIgnoreCase))continue;var n=output.CreateEntry(e.FullName,CompressionLevel.Optimal);if(e.Name!="")using(var a=e.Open())using(var b=n.Open())a.CopyTo(b);}}}
    }
}
