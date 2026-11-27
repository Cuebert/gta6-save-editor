using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Globalization;
using D = System.Collections.Generic.Dictionary<string,object>;

internal class Editor : Form {
    readonly Color navy=Color.FromArgb(24,39,50), mint=Color.FromArgb(18,100,89);
    readonly TextBox image=new TextBox(), source=new TextBox(), title=new TextBox(), slot=new TextBox(), display=new TextBox(), savedAt=new TextBox();
    readonly Label summary=new Label(),status=new Label();
    readonly DataGridView grid=new DataGridView();
    readonly FlowLayoutPanel actions=new FlowLayoutPanel();
    readonly Dictionary<string,string> labels=new Dictionary<string,string>{
        {"clockHour","World clock · hour"},{"clockMinute","World clock · minute"},{"clockSecond","World clock · second"},
        {"checkpointHour","Checkpoint time · hour"},{"checkpointMinute","Checkpoint time · minute"},{"stash","Bed stash"},{"cash","Wallet cash"}};
    D current; string loadedPath,loadedImage;
    readonly TableLayoutPanel shell=new TableLayoutPanel();
    public Editor(){
        Text="StorySave  |  GTA VI"; Font=new Font("Segoe UI",10); BackColor=Color.White;
        StartPosition=FormStartPosition.CenterScreen;MinimumSize=new Size(760,640);ClientSize=new Size(950,760);
        AutoScaleMode=AutoScaleMode.Dpi; shell.Dock=DockStyle.Fill;shell.RowCount=6;shell.ColumnCount=1;shell.Padding=new Padding(18,14,18,12);
        foreach(int height in new[]{66,108,70,0,88,36})shell.RowStyles.Add(height==0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,height));
        Controls.Add(shell);
        var banner=new TableLayoutPanel{Dock=DockStyle.Fill,BackColor=navy,ColumnCount=1,RowCount=2,Padding=new Padding(12,4,8,4)};
        banner.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
        banner.Controls.Add(new Label{Text="StorySave",ForeColor=Color.White,AutoSize=true,Font=new Font("Segoe UI Semibold",18)});
        banner.Controls.Add(new Label{Text="GTA VI   /   Xbox Series story saves",ForeColor=Color.Gainsboro,AutoSize=true});
        shell.Controls.Add(banner,0,0);
        var files=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=2,Padding=new Padding(0,12,0,0)};
        foreach(int w in new[]{106,0,82,102})files.ColumnStyles.Add(w==0?new ColumnStyle(SizeType.Percent,100):new ColumnStyle(SizeType.Absolute,w));
        Action<int,string,TextBox> line=(r,l,t)=>{files.Controls.Add(LabelFor(l),0,r);t.Anchor=AnchorStyles.Left|AnchorStyles.Right;files.Controls.Add(t,1,r);};
        line(0,"Title image",image);line(1,"Save source",source);image.Text=Environment.GetEnvironmentVariable("STORYSAVE_IMAGE")??"";
        files.Controls.Add(ButtonFor("Browse…",()=>Pick(image,true)),2,0);
        files.Controls.Add(ButtonFor("Browse…",()=>Pick(source,false)),2,1);
        files.Controls.Add(ButtonFor("Find saves…",async()=>await Find()),3,0);
        files.Controls.Add(ButtonFor("Inspect",async()=>await Inspect()),3,1);
        shell.Controls.Add(files,0,1);
        summary.Dock=DockStyle.Fill;summary.ForeColor=mint;summary.TextAlign=ContentAlignment.MiddleLeft;summary.AutoEllipsis=true;
        summary.Text="Open a save, a VIctory manifest or an archive. Select the title image for full validation and editing.";shell.Controls.Add(summary,0,2);
        var tabs=new TabControl{Dock=DockStyle.Fill};
        TabPage fieldsTab=new TabPage("Game state"){Padding=new Padding(8)},meta=new TabPage("Slot and title"){Padding=new Padding(12)};
        tabs.TabPages.Add(fieldsTab);tabs.TabPages.Add(meta);shell.Controls.Add(tabs,0,3);
        grid.Dock=DockStyle.Fill;grid.BackgroundColor=Color.White;grid.BorderStyle=BorderStyle.None;grid.RowHeadersVisible=false;grid.AllowUserToAddRows=false;
        grid.AllowUserToDeleteRows=false;grid.AllowUserToResizeRows=false;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;grid.RowTemplate.Height=34;
        grid.SelectionMode=DataGridViewSelectionMode.CellSelect;grid.MultiSelect=false;grid.EditMode=DataGridViewEditMode.EditOnEnter;
        grid.Columns.Add("field","Field");grid.Columns.Add("range","Range");grid.Columns.Add("old","Saved");grid.Columns.Add("new","New value");
        grid.Columns[0].FillWeight=170;grid.Columns[0].ReadOnly=grid.Columns[1].ReadOnly=grid.Columns[2].ReadOnly=true;
        foreach(DataGridViewColumn col in grid.Columns)col.SortMode=DataGridViewColumnSortMode.NotSortable;
        grid.Columns[3].DefaultCellStyle.BackColor=Color.FromArgb(229,246,239);fieldsTab.Controls.Add(grid);
        var metadata=new TableLayoutPanel{Dock=DockStyle.Top,Height=185,ColumnCount=2,RowCount=4};metadata.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,165));metadata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        int row=0;foreach(var pair in new[]{Tuple.Create("ASAV title",title),Tuple.Create("Story slot",slot),Tuple.Create("Provider display",display),Tuple.Create("Saved at (UTC)",savedAt)}){
            metadata.Controls.Add(LabelFor(pair.Item1),0,row);pair.Item2.Anchor=AnchorStyles.Left|AnchorStyles.Right;metadata.Controls.Add(pair.Item2,1,row++);}
        meta.Controls.Add(metadata);
        actions.Dock=DockStyle.Fill;actions.Padding=new Padding(0,9,0,2);actions.WrapContents=true;
        actions.Controls.Add(ButtonFor("Preview edits…",async()=>await Save("edit")));
        actions.Controls.Add(ButtonFor("Use story donor…",async()=>await Save("progress")));
        actions.Controls.Add(ButtonFor("Back up…",async()=>await Save("backup")));
        actions.Controls.Add(ButtonFor("Export data…",async()=>await Save("export")));
        actions.Controls.Add(ButtonFor("Install slot…",async()=>await Save("import")));
        actions.Controls.Add(ButtonFor("Restore backup…",async()=>await Save("restore")));
        actions.Enabled=false;shell.Controls.Add(actions,0,4);
        status.Dock=DockStyle.Fill;status.TextAlign=ContentAlignment.MiddleLeft;status.AutoEllipsis=true;status.ForeColor=navy;shell.Controls.Add(status,0,5);
        source.TextChanged+=(s,e)=>Clear();image.TextChanged+=(s,e)=>Clear();
    }
    static Label LabelFor(string s){return new Label{Text=s,AutoSize=true,Anchor=AnchorStyles.Left};}
    static Button ButtonFor(string label,Action fn){
        var b=new Button{Text=label,AutoSize=true,Height=32,Anchor=AnchorStyles.Left,Padding=new Padding(3,0,3,0),UseVisualStyleBackColor=true};
        b.Click+=(s,e)=>fn();return b;
    }
    void Clear(){current=null;actions.Enabled=false;grid.Rows.Clear();title.Clear();slot.Clear();display.Clear();savedAt.Clear();summary.Text="Inspect this source to view its fields.";status.Text="";}
    string Browse(string filter){using(var dlg=new OpenFileDialog{Filter=filter})return dlg.ShowDialog(this)==DialogResult.OK?dlg.FileName:null;}
    void Pick(TextBox box,bool exe){var p=Browse(exe?"Xbox title image (*.exe)|*.exe":"Story archives and ASAV (*.viss;*.asav)|*.viss;*.asav|All files (includes manifest and numbered blobs)|*.*");if(p!=null)box.Text=p;}
    string Folder(string text){using(var d=new FolderBrowserDialog{Description=text})return d.ShowDialog(this)==DialogResult.OK?d.SelectedPath:null;}
    async Task<D> Call(List<string> args){
        shell.Enabled=false;UseWaitCursor=true;status.ForeColor=navy;status.Text="Working…";
        try{return await Task.Run(()=>Bridge.Call(args));}
        finally{if(!IsDisposed){shell.Enabled=true;UseWaitCursor=false;}}
    }
    void Fail(Exception e){status.Text=e.Message;status.ForeColor=Color.Firebrick;}
    static string Choose(IWin32Window owner,string heading,List<string> items){
        using(var f=new Form{Text=heading,StartPosition=FormStartPosition.CenterParent,Size=new Size(820,370),MinimizeBox=false,MaximizeBox=false}){
            var list=new ListBox{Dock=DockStyle.Fill,HorizontalScrollbar=true};list.Items.AddRange(items.ToArray());if(items.Count>0)list.SelectedIndex=0;
            var ok=new Button{Text="Select",Dock=DockStyle.Bottom,Height=38,DialogResult=DialogResult.OK};f.Controls.Add(list);f.Controls.Add(ok);f.AcceptButton=ok;
            list.DoubleClick+=(s,e)=>{if(list.SelectedIndex>=0)f.DialogResult=DialogResult.OK;};return f.ShowDialog(owner)==DialogResult.OK?(string)list.SelectedItem:null;
        }
    }
    async Task Find(){
        try{var dir=Folder("Choose the save provider, title data folder, or backup folder.");if(dir==null)return;
            var r=await Call(new List<string>{"discover","--root",dir});
            var rows=((System.Collections.IEnumerable)r["items"]).Cast<D>().ToArray();var errors=((System.Collections.IEnumerable)r["issues"]).Cast<D>().ToArray();
            if(rows.Length==0){status.Text=errors.Length==0?"No supported slots found.":Convert.ToString(errors[0]["message"]);return;}
            var opts=rows.Select(x=>x["title"]+"   ·   "+x["slot"]+"   |   "+x["path"]).ToList();
            string selected=Choose(this,"Choose a story save",opts);
            if(selected!=null){source.Text=(string)rows[opts.IndexOf(selected)]["path"];await Inspect();}
            else status.Text="Discovery finished.";
        }catch(Exception e){Fail(e);}
    }
    List<string> Args(string cmd){
        var a=new List<string>{cmd,"--input",source.Text};if(image.Text.Length>0)a.AddRange(new[]{"--image",image.Text});return a;
    }
    async Task Inspect(){
        try{Clear();var r=await Call(Args("inspect"));current=r;loadedPath=source.Text;loadedImage=image.Text;
            title.Text=(string)r["title"];slot.Text=(string)r["slot"];display.Text=(string)r["display"];
            ulong seconds=UInt64.Parse((string)r["savedUnixSeconds"],CultureInfo.InvariantCulture);
            savedAt.Text=seconds<=253402300799UL?new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(seconds).ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture):"";
            string msg=title.Text+"    ·    "+slot.Text+"    ·    "+r["source"];
            if(r.ContainsKey("fields")){
                foreach(var entry in (D)r["fields"]){var f=(D)entry.Value;string label=f.ContainsKey("label")?(string)f["label"]:labels[entry.Key];int i=grid.Rows.Add(label,f["min"]+" – "+f["max"],f["value"],f["value"]);grid.Rows[i].Tag=entry.Key;}
                var story=(D)r["story"];if(story.ContainsKey("completionRecords"))msg+="    ·    "+story["completionRecords"]+" completion records";
                if(story.ContainsKey("playerPosition"))msg+="\r\nSaved player position   "+String.Join(", ",((System.Collections.IEnumerable)story["playerPosition"]).Cast<object>().Select(n=>Convert.ToDouble(n).ToString("0.00")));
                status.Text="Verified both game headers, the integrity trailer and the JSAV index.";
            }else status.Text="Header inspection only. Select the supported title image to authenticate the game state.";
            if((string)r["source"]=="raw-asav")status.Text+=" Provider header reconstructed.";
            summary.Text=msg;actions.Enabled=true;actions.Controls[0].Enabled=actions.Controls[1].Enabled=r.ContainsKey("fields");actions.Controls[5].Enabled=(string)r["source"]=="archive";
        }catch(Exception e){Fail(e);}
    }
    async Task Save(string cmd){
        try{
            if(current==null||source.Text!=loadedPath||image.Text!=loadedImage)throw new Exception("Inspect the selected save first.");
            var args=Args(cmd);string output,format="archive";
            if(cmd=="progress"){
                var f=Browse("Story donor (manifest, blob, ASAV, VISS or decoded JSAV)|*.*");if(f==null)return;args.AddRange(new[]{"--donor",f});
                using(var stream=File.OpenRead(f)){
                    var magic=new byte[4];
                    if(stream.Read(magic,0,4)==4 && System.Text.Encoding.ASCII.GetString(magic)=="JSAV"){
                        var header=Browse("Matching 368-byte donor ASAV header|*.bin|All files|*.*");if(header==null)return;args.AddRange(new[]{"--donor-header",header});
                    }
                }
            }
            if(cmd=="edit"||cmd=="progress"){
                foreach(var f in new[]{Tuple.Create("title",title),Tuple.Create("slot",slot),Tuple.Create("display",display)})
                    if(f.Item2.Text!=(string)current[f.Item1])args.AddRange(new[]{"--"+f.Item1,f.Item2.Text});
                if(savedAt.Text.Length>0){
                    DateTime utc;
                    if(!DateTime.TryParseExact(savedAt.Text,"yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out utc))
                        throw new Exception("Enter UTC time as yyyy-MM-dd HH:mm:ss.");
                    string epoch=((long)(utc-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalSeconds).ToString(CultureInfo.InvariantCulture);
                    if(epoch!=(string)current["savedUnixSeconds"])args.AddRange(new[]{"--saved-at",epoch});
                }
                grid.EndEdit();foreach(DataGridViewRow row in grid.Rows){
                    string v=Convert.ToString(row.Cells[3].Value).Trim();
                    if(v!=Convert.ToString(row.Cells[2].Value))args.AddRange(new[]{"--set",row.Tag+"="+v});
                }
            }
            if(cmd=="import"||cmd=="restore"){
                format=Choose(this,"Destination runtime",new List<string>{"victory","xcl"});if(format==null)return;
                output=Folder("Choose the provider folder. StorySave creates a new slot inside it.");if(output==null)return;
            }else{
                format=cmd=="export"?"asav":"archive";string ext=format=="asav"?"asav":"viss";
                bool decoded=cmd=="export" && current.ContainsKey("fields");
                string filter=decoded?"Packed ASAV|*.asav|Decoded JSAV|*.jsav":ext.ToUpperInvariant()+" files|*."+ext;
                using(var d=new SaveFileDialog{Filter=filter,FileName=slot.Text+"-"+cmd,OverwritePrompt=false,AddExtension=true}){
                    if(d.ShowDialog(this)!=DialogResult.OK)return;output=d.FileName;if(decoded&&d.FilterIndex==2)format="jsav";}
            }
            if(cmd!="backup")args.AddRange(new[]{"--format",format});args.AddRange(new[]{"--out",output});
            var preview=await Call(args.Concat(new[]{"--dry-run"}).ToList());var lines=new List<string>();
            foreach(D change in ((System.Collections.IEnumerable)preview["changes"]).Cast<D>()){
                if((string)change["field"]=="wholeStorySnapshot")lines.Add("Replace the entire story state with donor “"+change["afterTitle"]+"”.");
                else lines.Add(change["field"]+"     "+change["before"]+"   →   "+change["after"]);}
            if(lines.Count==0)lines.Add("Copy the current save bytes.");
            lines.Add("\r\nDestination\r\n"+preview["output"]);lines.Add("\r\nStory integrity trailer   ·   "+preview["integrityTrailer"]);
            if(MessageBox.Show(this,String.Join("\r\n",lines.ToArray()),"Write this previewed copy?",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK){status.Text="Preview closed.";return;}
            args.AddRange(new[]{"--expect",(string)preview["planSha256"]});var r=await Call(args);status.Text="Saved and verified   ·   "+r["output"];
        }catch(Exception e){Fail(e);}
    }
    [STAThread] public static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Editor());}
}

