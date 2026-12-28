using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Collections.Generic;

namespace Cases.Patch
{
    internal sealed class OptIn:CheckBox
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            g.Clear(BackColor);
            int size=(int)(Height*.62),top=(Height-size)/2;
            var color=Enabled?(Checked?Color.FromArgb(141,236,179):ForeColor):Color.Gray;
            using(var border=new Pen(color))g.DrawRectangle(border,1,top,size,size);
            if(Checked){
                using(var pen=new Pen(color,Math.Max(1f,Height/12f))){
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.DrawLines(pen,new[]{new PointF(.21f*size,top+.51f*size),new PointF(.46f*size,top+.76f*size),new PointF(.86f*size,top+.21f*size)});
                }
            }
            int left=(int)(size*1.6f);
            TextRenderer.DrawText(g,Text,Font,new Rectangle(left,0,Width-left,Height),color,
                TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter);
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,color,BackColor);
        }
    }
    internal sealed class Wizard:Form
    {
        static readonly Color Ink=Color.FromArgb(8,13,13),Well=Color.FromArgb(16,26,25),Line=Color.FromArgb(52,73,65);
        static readonly Color Paper=Color.FromArgb(250,243,216),Mist=Color.FromArgb(171,195,178),Amber=Color.FromArgb(241,206,121);
        static readonly Color Fire=Color.FromArgb(184,40,30),Green=Color.FromArgb(135,226,172);
        const int W=1080,H=686;
        readonly float zoom;
        readonly TextBox source,target;
        readonly Button langES,langEN,srcBtn,dstBtn,action,minor,cancel,classic,full,previous,next;
        readonly CheckBox dx;
        readonly Label feedback;
        readonly ToolTip tip=new ToolTip();
        readonly List<Image> shots=new List<Image>();
        readonly List<Font> fontCache=new List<Font>();
        bool es,light,complete,busy,checking,warning;
        int progress,slide;
        CancellationTokenSource cancelSource;
        DateTime changed;
        System.Windows.Forms.Timer gallery;
        string folder;
        int S(float n){return (int)Math.Round(n*zoom);}
        Rectangle Box(int x,int y,int w,int h){return new Rectangle(S(x),S(y),S(w),S(h));}
        string T(string spanish,string english){return es?spanish:english;}
        Font F(float size,bool bold=false,string name="Segoe UI"){
            float px=(float)Math.Round(zoom*size,2);
            var style=bold?FontStyle.Bold:FontStyle.Regular;
            var found=fontCache.FirstOrDefault(f=>f.Name==name && Math.Abs(f.Size-px)<.02 && f.Style==style);
            if(found!=null)return found;
            var created=new Font(name,px,style,GraphicsUnit.Pixel);
            fontCache.Add(created);
            return created;
        }
        public Wizard(bool spanish,float forcedScale=0)
        {
            es=spanish;
            AutoScaleMode=AutoScaleMode.None;
            var area=Screen.PrimaryScreen.WorkingArea;
            using(var g=Graphics.FromHwnd(IntPtr.Zero)){
                zoom=forcedScale>0?forcedScale:Math.Max(.64f,Math.Min(1.9f,Math.Min(g.DpiX/96f,Math.Min((area.Width-32f)/W,(area.Height-58f)/H))));
            }
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
            ClientSize=new Size(S(W),S(H));
            FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;
            StartPosition=FormStartPosition.CenterScreen;
            BackColor=Ink;ForeColor=Paper;Font=F(15);
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            ShowIcon=Icon!=null;
            langES=Btn(900,30,65,35,()=>Language(true));
            langEN=Btn(970,30,65,35,()=>Language(false));
            langES.Text="ES";langEN.Text="EN";
            source=Field(512,167,408,Install.DefaultPC());
            srcBtn=Btn(929,159,108,43,()=>Browse(true));
            target=Field(512,259,408,Install.DefaultTarget());
            dstBtn=Btn(929,251,108,43,()=>Browse(false));
            full=Btn(510,349,258,58,()=>Mode(false));
            classic=Btn(779,349,258,58,()=>Mode(true));
            dx=new OptIn{Bounds=Box(511,449,526,30),FlatStyle=FlatStyle.Standard,ForeColor=Mist,Font=F(14),AutoSize=false,UseVisualStyleBackColor=false,BackColor=Ink};
            Controls.Add(dx);
            feedback=new Label{Bounds=Box(510,493,527,58),ForeColor=Mist,Font=F(15),UseMnemonic=false,BackColor=Ink,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
            Controls.Add(feedback);
            minor=Btn(510,589,196,57,Secondary);
            action=Btn(717,589,320,57,Primary);
            action.Font=F(19,true);
            cancel=Btn(34,600,136,39,()=>{if(busy)Stop();else Close();});
            previous=Btn(369,410,40,34,()=>Cycle(-1));
            next=Btn(416,410,40,34,()=>Cycle(1));
            previous.Text="‹";next.Text="›";previous.Font=next.Font=F(22,true);
            AcceptButton=action;CancelButton=cancel;
            foreach(string k in new[]{"es0","en0","es1","en1","es2","en2"}){
                using(Stream stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(k))
                using(var b=new Bitmap(stream))shots.Add(new Bitmap(b));
            }
            gallery=new System.Windows.Forms.Timer{Interval=8000};
            gallery.Tick+=(s,e)=>{if(!complete && !warning)Cycle(1);};
            Shown+=(s,e)=>{
                if(forcedScale==0)gallery.Start();
                if(string.IsNullOrEmpty(source.Text))srcBtn.Focus();else minor.Focus();
            };
            FormClosing+=(s,e)=>{if(busy){e.Cancel=true;Stop();}};
            FormClosed+=(s,e)=>{gallery.Dispose();tip.Dispose();foreach(var img in shots)img.Dispose();foreach(var f in fontCache)f.Dispose();};
            source.TextChanged+=(s,e)=>ResetStatus();
            target.TextChanged+=(s,e)=>ResetStatus();
            dx.CheckedChanged+=(s,e)=>ResetStatus();
            Language(es);
        }
        Button Btn(int x,int y,int w,int h,Action click)
        {
            var b=new Button{Bounds=Box(x,y,w,h),ForeColor=Paper,BackColor=Well,Font=F(15,true),FlatStyle=FlatStyle.Flat,
                TextAlign=ContentAlignment.MiddleCenter,Cursor=Cursors.Hand,UseVisualStyleBackColor=false,UseMnemonic=false};
            b.FlatAppearance.BorderColor=Line;b.FlatAppearance.BorderSize=1;
            b.FlatAppearance.MouseOverBackColor=Color.FromArgb(42,65,57);
            b.Click+=(s,e)=>click();
            Controls.Add(b);
            return b;
        }
        TextBox Field(int x,int y,int w,string value)
        {
            var t=new TextBox{Bounds=Box(x+8,y+1,w-14,32),BackColor=Well,ForeColor=Paper,BorderStyle=BorderStyle.None,Font=F(16),Text=value,MaxLength=190};
            t.GotFocus+=(s,e)=>Invalidate();
            t.LostFocus+=(s,e)=>Invalidate();
            Controls.Add(t);return t;
        }
        void Browse(bool pc)
        {
            using(var dlg=new FolderBrowserDialog()){
                dlg.Description=pc?T("Selecciona la carpeta del juego original de PC.","Select the original PC game folder."):
                    T("Elige dónde crear la nueva carpeta del remaster.","Select where to create the new remaster folder.");
                dlg.ShowNewFolderButton=!pc;
                if(pc && Directory.Exists(source.Text))dlg.SelectedPath=source.Text;
                if(!pc){try{var p=Path.GetDirectoryName(target.Text);if(Directory.Exists(p))dlg.SelectedPath=p;}catch(ArgumentException){}}
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                if(pc)source.Text=dlg.SelectedPath;else target.Text=Install.NewTarget(dlg.SelectedPath);
            }
        }
        void Cycle(int direction)
        {
            slide=(slide+direction+3)%3;Invalidate();
            if(gallery.Enabled){gallery.Stop();gallery.Start();}
        }
        void Mode(bool minimal)
        {
            light=minimal;
            SetSelected(full,!light);SetSelected(classic,light);
            ResetStatus();
        }
        static void SetSelected(Button b,bool active)
        {
            b.BackColor=active?Color.FromArgb(27,59,46):Well;
            b.ForeColor=active?Green:Mist;
            b.FlatAppearance.BorderColor=active?Green:Line;
            b.FlatAppearance.BorderSize=active?2:1;
        }
#if REVIEW
        internal void Review()
        {
            FormBorderStyle=FormBorderStyle.None;
            ClientSize=new Size(S(W),S(H));
            source.Text=@"D:\SEGA\THE HOUSE OF THE DEAD3_EU";
            target.Text=@"D:\Games\HOTD3 Remaster x64";
            CreateControl();
            var handle=Handle;
            foreach(Control c in Controls){var h=c.Handle;}
            PerformLayout();
        }
#endif
        void Language(bool spanish)
        {
            es=spanish;
            Text=T("The House of the Dead III  |  Instalador x64","The House of the Dead III  |  x64 Setup");
            SetSelected(langES,es);SetSelected(langEN,!es);
            langES.AccessibleName="Español";langEN.AccessibleName="English";
            srcBtn.Text=dstBtn.Text=T("Elegir…","Browse…");
            source.AccessibleName=T("Juego original de PC","Original PC game");
            target.AccessibleName=T("Destino nuevo","New destination");
            srcBtn.AccessibleName=source.AccessibleName;dstBtn.AccessibleName=target.AccessibleName;
            tip.SetToolTip(source,T("Carpeta que contiene exe, fs, fs2, media y mvi.","The folder containing exe, fs, fs2, media and mvi."));
            tip.SetToolTip(target,T("Debe ser una carpeta que aún no exista.","Enter a new folder that does not exist yet."));
            previous.AccessibleName=T("Captura anterior","Previous screenshot");
            next.AccessibleName=T("Captura siguiente","Next screenshot");
            full.Text=T("COMPLETA   /   HD","FULL   /   HD");
            classic.Text=T("LIGERA   /   PC","LITE   /   PC");
            tip.SetToolTip(full,T("Reconstruye las texturas en tu PC con filtros clásicos.","Rebuilds textures on your PC with classic filters."));
            tip.SetToolTip(classic,T("Solo gráficos originales de PC. Se conservan todos los modos.","Uses original PC textures. All game modes remain available."));
            dx.Text=LegacyDx.Installed?T("Descargar DirectX de Microsoft para esta carpeta (9,4 MiB)","Download Microsoft DirectX for this folder (9.4 MiB)"):
                T("Falta DirectX: autorizar descarga de Microsoft (9,4 MiB)","DirectX missing: allow download from Microsoft (9.4 MiB)");
            tip.SetToolTip(dx,T("Solo las DLL x64. No se modifica Windows. ","x64 DLLs only. No changes to Windows. ")+LegacyDx.Link);
            Mode(light);RefreshButtons();
        }
        void ResetStatus()
        {
            if(busy||complete)return;
            warning=false;progress=0;
            Note(T("Se comprobarán 624 archivos. El juego original no se modificará.",
                   "624 files will be checked. Your original game will remain unchanged."),Mist);
            Invalidate();
        }
        void Note(string s,Color ink)
        {
            feedback.Text=s;feedback.ForeColor=ink;tip.SetToolTip(feedback,s);
        }
        void RefreshButtons()
        {
            bool open=!busy&&!complete;
            foreach(var c in new Control[]{langES,langEN,full,classic,srcBtn,dstBtn,dx})c.Enabled=open;
            source.ReadOnly=target.ReadOnly=!open;
            action.BackColor=complete?Color.FromArgb(21,101,68):Fire;
            action.FlatAppearance.MouseOverBackColor=complete?Color.FromArgb(35,124,80):Color.FromArgb(207,52,36);
            action.FlatAppearance.BorderColor=complete?Green:Color.FromArgb(250,111,74);
            action.ForeColor=Color.White;
            action.Enabled=minor.Enabled=!busy;
            minor.Text=complete?T("Abrir carpeta","Open folder"):T("Comprobar copia","Check copy");
            action.Text=complete?T("JUGAR  ›","PLAY  ›"):busy?(checking?T("COMPROBANDO…","CHECKING…"):T("INSTALANDO…","INSTALLING…")):T("INSTALAR PARCHE  ›","INSTALL PATCH  ›");
            cancel.Enabled=true;cancel.Text=busy?T("Cancelar","Cancel"):T("Cerrar","Close");
            Invalidate();
        }
        void Primary(){if(complete)Open(true);else Begin(false);}
        void Secondary(){if(complete)Open(false);else Begin(true);}
        void Stop()
        {
            if(cancelSource!=null)cancelSource.Cancel();
            cancel.Enabled=false;
            Note(T("Cancelando y limpiando archivos temporales…","Cancelling and cleaning up temporary files…"),Amber);
        }
        void Open(bool play)
        {
            try{
                if(play){
                    string path=Path.Combine(folder,"HOTD3Native64.exe");
                    using(var pack=new Payload()){
                        foreach(var file in new[]{"HOTD3Native64.exe","ec.dll","ec_guia.dll","ec_rtc_0250.dll"})
                            if(SafePath.HashFile(Path.Combine(folder,file))!=pack.Digest("mod/"+file))
                                throw new IOException("SHA-256: "+file);
                    }
                    Process.Start(new ProcessStartInfo(path){WorkingDirectory=folder,UseShellExecute=false});
                    Close();
                }else Process.Start(new ProcessStartInfo(folder){UseShellExecute=true,Verb="open"});
            }catch(Exception ex){Note(ex.Message,Amber);}
        }
        async void Begin(bool check)
        {
            if(busy||complete)return;
            if(string.IsNullOrWhiteSpace(source.Text)){
                Note(T("Elige primero la carpeta del juego original de PC.","Select your original PC game folder first."),Amber);
                srcBtn.Focus();return;
            }
            if(!check && string.IsNullOrWhiteSpace(target.Text)){
                Note(T("Elige una carpeta nueva para el remaster.","Choose a new folder for the remaster."),Amber);
                dstBtn.Focus();return;
            }
            var req=new Request{Spanish=es,Source=source.Text,Target=target.Text,CheckOnly=check,DownloadDx=dx.Checked,Classic=light};
            warning=false;checking=check;busy=true;progress=0;
            RefreshButtons();changed=DateTime.MinValue;
            cancelSource=new CancellationTokenSource();
            var token=cancelSource.Token;
            var worker=new Install(req,(n,s)=>{
                var now=DateTime.UtcNow;
                if((now-changed).TotalMilliseconds<75 && n<100)return;
                changed=now;
                BeginInvoke(new Action(()=>{
                    if(!busy||token.IsCancellationRequested)return;
                    progress=n;Note(s,n==100?Green:Paper);Invalidate();
                }));
            },token);
            try{
                await Task.Run(()=>worker.Run());
                complete=!check;
                folder=req.Target;
                progress=100;
                string msg=check?T("Copia compatible. 624 archivos verificados.","Compatible installation. 624 files verified."):
                    T("Listo. Puedes abrir el juego o ver los archivos instalados.","All set. Launch the game or open the installation folder.");
                if(worker.Restored>0)msg+=T(" Usados desde la copia de seguridad: "," Used from backup: ")+worker.Restored+".";
                Note(msg,Green);
                if(complete){slide=2;gallery.Stop();}
            }catch(OperationCanceledException){
                progress=0;Note(T("Cancelado. No se instaló el parche.","Cancelled. The patch was not installed."),Amber);
            }catch(Exception ex){
                warning=true;progress=0;
                var e=ex.GetBaseException();
                string msg=e.Message;
                if(e is System.Net.WebException)msg=T("No se pudo descargar DirectX desde Microsoft. ","Could not download DirectX from Microsoft. ")+msg;
                Note(msg,Amber);
                if(msg.Length>110)MessageBox.Show(this,msg,T("No se pudo continuar","Cannot continue"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }finally{
                busy=false;cancelSource.Dispose();cancelSource=null;RefreshButtons();
                if(complete)action.Focus();
            }
        }
        void TextAt(Graphics g,string text,int x,int y,int w,int h,Font f,Color color,TextFormatFlags alignment=TextFormatFlags.Left)
        {
            var flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|alignment;
            TextRenderer.DrawText(g,text,f,Box(x,y,w,h),color,flags);
        }
        void Fill(Graphics g,Color c,int x,int y,int w,int h)
        {
            using(var b=new SolidBrush(c))g.FillRectangle(b,Box(x,y,w,h));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if(shots.Count<6||zoom<=0)return;
            var g=e.Graphics;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            Fill(g,Color.FromArgb(11,20,19),0,0,486,H);
            Fill(g,Line,485,0,1,H);
            Fill(g,Fire,0,0,486,5);
            Fill(g,Line,0,95,W,1);
            TextAt(g,"ESTUDIO CASES",34,14,230,25,F(14,true),Amber);
            TextAt(g,"THE HOUSE OF THE DEAD III",33,35,445,48,F(27,true,"Georgia"),Paper);
            TextAt(g,"PC  /  WINDOWS x64",510,13,340,26,F(14,true),Amber);
            TextAt(g,complete?T("Instalación completada","Installation complete"):T("Instalar el remaster","Install the remaster"),509,33,380,46,F(28,true),Paper);
            TextAt(g,T("CAPTURAS DEL JUEGO","IN-GAME SCREENSHOTS"),34,110,340,25,F(13,true),Mist);
            TextAt(g,"0"+(slide+1)+"  /  03",350,110,105,25,F(14,true),Amber,TextFormatFlags.Right);
            Fill(g,Color.FromArgb(68,92,77),33,151,424,240);
            g.DrawImage(shots[slide*2+(es?0:1)],Box(34,152,422,238));
            TextAt(g,slide==0?T("Prólogo","Prologue"):slide==1?T("Pausa y opciones","Pause and options"):T("Galería de trofeos","Trophy gallery"),34,404,330,43,F(21,true),Paper);
            Fill(g,Line,34,467,422,1);
            TextAt(g,"HD EDITION    /    REMASTER",34,483,385,29,F(16,true),Amber);
            TextAt(g,T("Campaña  ·  Contrarreloj  ·  Práctica","Campaign  ·  Time Attack  ·  Practice"),34,517,418,26,F(17),Paper);
            TextAt(g,T("Cooperativo local y online con EC Play 2.1","Local and online co-op with EC Play 2.1"),34,547,420,26,F(16),Mist);
            TextAt(g,"BUILD 296   /   PC EU",185,603,270,34,F(13,true),Mist,TextFormatFlags.Right);
            TextAt(g,"01",510,113,38,33,F(16,true),Amber);
            TextAt(g,T("Copia original de PC","Original PC installation"),546,113,489,33,F(19,true),Paper);
            TextAt(g,"02",510,205,38,38,F(16,true),Amber);
            TextAt(g,T("Carpeta nueva de destino","New destination folder"),546,205,489,38,F(19,true),Paper);
            Fill(g,Well,510,159,410,43);Fill(g,source.Focused?Green:Line,510,201,410,1);
            Fill(g,Well,510,251,410,43);Fill(g,target.Focused?Green:Line,510,293,410,1);
            TextAt(g,"03",510,305,38,34,F(16,true),Amber);
            TextAt(g,T("Texturas","Textures"),546,305,280,34,F(19,true),Paper);
            TextAt(g,light?T("600 MB libres","600 MB free"):T("1,5 GB libres","1.5 GB free"),800,305,236,34,F(14,true),Mist,TextFormatFlags.Right);
            TextAt(g,light?T("Texturas originales. Recomendada para equipos modestos.","Original textures. Recommended for lower-end PCs."):
                T("Gráficos HD reconstruidos en tu PC, sin IA.","HD graphics rebuilt locally on your PC, without AI."),511,412,529,31,F(15),Mist);
            Fill(g,Line,510,484,527,1);
            Fill(g,Line,510,556,527,5);
            if(progress>0)Fill(g,complete?Green:Amber,510,556,Math.Max(1,527*progress/100),5);
            if(busy)TextAt(g,progress+" %",940,561,96,23,F(14,true),Amber,TextFormatFlags.Right);
            Fill(g,Line,0,663,W,1);
            TextAt(g,T("MOD NO OFICIAL    /    REQUIERE EL JUEGO ORIGINAL PARA PC","UNOFFICIAL MOD    /    ORIGINAL PC GAME REQUIRED"),34,663,W-65,22,F(11,true),Mist);
        }
    }
}
