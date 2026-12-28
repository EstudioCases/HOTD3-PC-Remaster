using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Threading;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;

[assembly: AssemblyTitle("HOTD3 PC Remaster | x64 Patch")]
[assembly: AssemblyDescription("Unofficial PC patch installer / Instalador no oficial de PC")]
[assembly: AssemblyCompany("Estudio Cases")]
[assembly: AssemblyProduct("HOTD3 PC Remaster")]
[assembly: AssemblyVersion("296.0.0.0")]
[assembly: AssemblyFileVersion("296.0.0.0")]

namespace Cases.Patch
{
    internal static class Program
    {
        [DllImport("kernel32")]
        static extern bool SetDefaultDllDirectories(uint flags);
        static void Help(){
            Console.WriteLine("HOTD3 PC Remaster | 296\n--check --source DIR [--lang es|en]\n--install --source DIR --target NEWDIR [--lite] [--download-dx] [--lang es|en]\n--help");
        }
        [STAThread]
        static int Main(string[] args)
        {
            bool es=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="es";
            try{
                SetDefaultDllDirectories(0x800);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                var a=new Request{Spanish=es};
                string mode=null;
                for(int i=0;i<args.Length;i++){
                    switch(args[i]){
                        case "--lang":
                            string lang=args[++i];
                            if(lang!="es"&&lang!="en")throw new ArgumentException("es / en");
                            es=a.Spanish=lang=="es";break;
                        case "--help":Help();return 0;
                        case "--source":a.Source=args[++i];break;
                        case "--target":a.Target=args[++i];break;
                        case "--download-dx":a.DownloadDx=true;break;
                        case "--lite":a.Classic=true;break;
                        case "--check":
                        case "--install":
                            if(mode!=null)throw new ArgumentException("Mode / Modo");
                            mode=args[i];break;
#if REVIEW
                        case "--review":
                            string output=Path.GetFullPath(args[++i]);
                            float scale=float.Parse(args[++i],CultureInfo.InvariantCulture);
                            using(var form=new Wizard(es,scale)){
                                form.Review();
                                using(var image=new Bitmap(form.ClientSize.Width,form.ClientSize.Height)){
                                    form.DrawToBitmap(image,new Rectangle(Point.Empty,form.ClientSize));
                                    using(var file=new FileStream(output,FileMode.CreateNew,FileAccess.Write))
                                        image.Save(file,ImageFormat.Png);
                                }
                            }
                            return 0;
#endif
                        default:throw new ArgumentException("Unknown option / Opción desconocida");
                    }
                }
                if(mode==null){
                    if(a.Source!=null || a.Target!=null || a.Classic || a.DownloadDx)throw new ArgumentException("--install / --check");
                    Application.Run(new Wizard(es));
                    return 0;
                }
                // A GUI subsystem executable has no console by default. Redirected handles
                // still need explicit UTF-8 so non-ASCII paths and errors round-trip.
                if(Console.IsOutputRedirected)Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});
                if(Console.IsErrorRedirected)Console.SetError(new StreamWriter(Console.OpenStandardError(),new UTF8Encoding(false)){AutoFlush=true});
                a.CheckOnly=mode=="--check";
                if(a.Source==null || (!a.CheckOnly && a.Target==null) || (a.CheckOnly && (a.Target!=null||a.DownloadDx||a.Classic))){
                    Help();return 64;
                }
                using(var stop=new CancellationTokenSource()){
                    Console.CancelKeyPress+=(s,e)=>{e.Cancel=true;stop.Cancel();};
                    int last=-10;
                    var work=new Install(a,(n,text)=>{
                        if(n-last>=5||n==100){Console.WriteLine(n+"%  "+text);last=n;}
                    },stop.Token);
                    work.Run();
                    Console.WriteLine("OK  /  624  /  backup: "+work.Restored);
                }
                return 0;
            }catch(OperationCanceledException){return 2;}
            catch(Exception ex){
                string text=ex.GetBaseException().Message;
                if(args.Length==0)MessageBox.Show(text,"HOTD3 PC Remaster",MessageBoxButtons.OK,MessageBoxIcon.Error);
                else Console.Error.WriteLine(text);
                return 1;
            }
        }
    }
}
