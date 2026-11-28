using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Visual helpers only. Native combo selection, list selection and save logic stay intact.
internal static class NativePalette
{
    [DllImport("uxtheme.dll", CharSet=CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr hwnd,string app,string id);
    [DllImport("user32.dll", CharSet=CharSet.Auto)]
    static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
    [StructLayout(LayoutKind.Sequential)]
    struct ComboInfo
    {
        public int cbSize;
        public Rectangle rcItem,rcButton;
        public int stateButton;
        public IntPtr hwndCombo,hwndItem,hwndList;
    }
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetComboBoxInfo(IntPtr hwnd,ref ComboInfo info);

    static void Theme(IntPtr hwnd,bool dark)
    {
        if(hwnd==IntPtr.Zero)return;
        try { SetWindowTheme(hwnd,dark?"DarkMode_Explorer":"Explorer",null); }
        catch(DllNotFoundException){} catch(EntryPointNotFoundException){}
    }
    public static void ComboPopup(ComboBox combo,bool dark)
    {
        if(!combo.IsHandleCreated)return;
        ComboInfo info=new ComboInfo();info.cbSize=Marshal.SizeOf(typeof(ComboInfo));
        if(GetComboBoxInfo(combo.Handle,ref info))Theme(info.hwndList,dark);
    }
    public static void List(ListView list,bool dark)
    {
        if(!list.IsHandleCreated)return;
        Theme(list.Handle,dark);
        Theme(SendMessage(list.Handle,0x101F,IntPtr.Zero,IntPtr.Zero),dark); // LVM_GETHEADER
    }
    public static void Caption(Form form,bool dark)
    {
        if(!form.IsHandleCreated)return;
        int mode=dark?1:0;
        try { if(DwmSetWindowAttribute(form.Handle,20,ref mode,4)!=0)DwmSetWindowAttribute(form.Handle,19,ref mode,4); }
        catch(DllNotFoundException){} catch(EntryPointNotFoundException){}
    }
}

internal sealed class PaletteComboBox : ComboBox
{
    Color fill,stroke,foreground,muted,hoverFill;
    bool dark,configured,hover;
    public void SetPalette(bool mode,Color background,Color border,Color text,Color inactive,Color active)
    {
        dark=mode;fill=background;stroke=border;foreground=text;muted=inactive;hoverFill=active;configured=true;
        NativePalette.ComboPopup(this,dark);Invalidate();
    }
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);if(configured)NativePalette.ComboPopup(this,dark);}
    protected override void OnDropDown(EventArgs e){base.OnDropDown(e);NativePalette.ComboPopup(this,dark);Invalidate();}
    protected override void OnDropDownClosed(EventArgs e){base.OnDropDownClosed(e);Invalidate();}
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
    protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
    protected override void OnSelectedIndexChanged(EventArgs e){base.OnSelectedIndexChanged(e);Invalidate();}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if(!configured||DropDownStyle!=ComboBoxStyle.DropDownList||!IsHandleCreated||IsDisposed)return;
        if(m.Msg==0x000F) // WM_PAINT; leave native input/keyboard/dropdown behavior unchanged.
        {
            using(Graphics g=Graphics.FromHwnd(Handle))PaintClosed(g);
        }
        else if(m.Msg==0x0318 && m.WParam!=IntPtr.Zero) // WM_PRINTCLIENT
        {
            using(Graphics g=Graphics.FromHdc(m.WParam))PaintClosed(g);
        }
    }
    void PaintClosed(Graphics g)
    {
        Rectangle r=ClientRectangle;if(r.Width<4||r.Height<4)return;
        int buttonWidth=Math.Min(r.Width/2,Math.Max(18,SystemInformation.VerticalScrollBarWidth+5));
        Rectangle arrow=new Rectangle(r.Right-buttonWidth,r.Top+1,buttonWidth-1,r.Height-2);
        using(SolidBrush b=new SolidBrush(fill))g.FillRectangle(b,r);
        using(SolidBrush b=new SolidBrush(Enabled&&(hover||DroppedDown)?hoverFill:fill))g.FillRectangle(b,arrow);
        using(Pen p=new Pen(Enabled&&Focused?foreground:stroke))g.DrawRectangle(p,r.X,r.Y,r.Width-1,r.Height-1);
        Color text=Enabled?foreground:muted;
        int x=arrow.Left+arrow.Width/2,y=arrow.Top+arrow.Height/2;
        using(Pen p=new Pen(text,1.5f)){g.DrawLine(p,x-4,y-2,x,y+2);g.DrawLine(p,x,y+2,x+4,y-2);}
        Rectangle t=new Rectangle(r.X+7,r.Y+1,Math.Max(1,r.Width-buttonWidth-10),r.Height-2);
        TextRenderer.DrawText(g,Text,Font,t,text,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
    }
}

internal sealed class PaletteButton : Button
{
    protected override void OnPaint(PaintEventArgs e)
    {
        if(Enabled||FlatStyle!=FlatStyle.Flat){base.OnPaint(e);return;}
        Color bg=BackColor;
        using(SolidBrush brush=new SolidBrush(bg))e.Graphics.FillRectangle(brush,ClientRectangle);
        if(FlatAppearance.BorderSize>0&&Width>1&&Height>1)
            using(Pen p=new Pen(FlatAppearance.BorderColor.IsEmpty?ForeColor:FlatAppearance.BorderColor))e.Graphics.DrawRectangle(p,0,0,Width-1,Height-1);
        Color fg=bg.GetBrightness()<0.57f?Color.FromArgb(210,219,230):Color.FromArgb(65,73,81);
        TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,fg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
    }
}

// No native page scrollbar: clipped content with painted, draggable, keyboard-accessible rails.
internal sealed class PaletteScrollHost : Panel, IMessageFilter
{
    readonly Panel viewport=new Panel();
    readonly TableLayoutPanel content;
    readonly ScrollRail vertical=new ScrollRail(false),horizontal=new ScrollRail(true);
    bool arranging,ready;
    int x,y,wheelX,wheelY;
    public PaletteScrollHost(TableLayoutPanel layout)
    {
        content=layout;Dock=DockStyle.Fill;Margin=Padding.Empty;Padding=Padding.Empty;
        viewport.Margin=Padding.Empty;viewport.Padding=Padding.Empty;
        Controls.Add(viewport);Controls.Add(vertical);Controls.Add(horizontal);
        content.Dock=DockStyle.None;content.AutoSize=false;viewport.Controls.Add(content);
        vertical.Changed+=delegate{y=vertical.Value;PositionContent();};
        horizontal.Changed+=delegate{x=horizontal.Value;PositionContent();};
        content.Layout+=delegate{Arrange();};
        content.ControlAdded+=delegate(object sender,ControlEventArgs e){WatchFocus(e.Control);Arrange();};
        foreach(Control c in content.Controls)WatchFocus(c);
        ready=true;Application.AddMessageFilter(this);Arrange();
    }
    public void SetPalette(Color canvas,Color rail,Color thumb)
    {
        BackColor=canvas;viewport.BackColor=canvas;vertical.SetPalette(canvas,rail,thumb);horizontal.SetPalette(canvas,rail,thumb);
    }
    protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);Arrange();}
    protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);Arrange();}
    protected override void Dispose(bool disposing){if(disposing){ready=false;Application.RemoveMessageFilter(this);}base.Dispose(disposing);}
    void WatchFocus(Control c)
    {
        if(c is Button||c is ComboBox||c is TextBox||c is ListView||c is CheckBox)c.Enter+=delegate{Reveal(c);};
        foreach(Control child in c.Controls)WatchFocus(child);
        c.ControlAdded+=delegate(object sender,ControlEventArgs e){WatchFocus(e.Control);};
    }
    void Reveal(Control c)
    {
        if(!ready||!Visible||!c.IsHandleCreated)return;
        Rectangle r=viewport.RectangleToClient(c.RectangleToScreen(c.ClientRectangle));
        if(r.Left<0)x+=r.Left;else if(r.Right>viewport.Width)x+=r.Right-viewport.Width;
        if(r.Top<0)y+=r.Top;else if(r.Bottom>viewport.Height)y+=r.Bottom-viewport.Height;
        PositionContent();
    }
    void Arrange()
    {
        if(!ready||arranging||IsDisposed||ClientSize.Width<=0||ClientSize.Height<=0)return;
        arranging=true;
        try
        {
            int thickness=Math.Max(12,SystemInformation.VerticalScrollBarWidth);
            int minWidth=content.MinimumSize.Width;
            int height=content.Padding.Vertical;
            for(int i=0;i<content.RowCount&&i<content.RowStyles.Count;i++)height+=(int)Math.Ceiling(content.RowStyles[i].Height);
            height=Math.Max(height,content.MinimumSize.Height);
            int vw=ClientSize.Width,vh=ClientSize.Height;
            bool v=height>vh,h=minWidth>vw;
            for(int i=0;i<2;i++){vw=Math.Max(1,ClientSize.Width-(v?thickness:0));vh=Math.Max(1,ClientSize.Height-(h?thickness:0));v=height>vh;h=minWidth>vw;}
            viewport.SetBounds(0,0,vw,vh);
            vertical.SetBounds(vw,0,thickness,vh);horizontal.SetBounds(0,vh,vw,thickness);
            vertical.Visible=v;horizontal.Visible=h;
            content.Size=new Size(Math.Max(minWidth,vw),Math.Max(height,1));
            vertical.SetExtent(content.Height,vh);horizontal.SetExtent(content.Width,vw);
            PositionContent();
        }
        finally{arranging=false;}
    }
    void PositionContent()
    {
        if(!ready)return;
        x=Math.Max(0,Math.Min(horizontal.Maximum,x));y=Math.Max(0,Math.Min(vertical.Maximum,y));
        horizontal.SetValue(x,false);vertical.SetValue(y,false);
        content.Location=new Point(-x,-y);
    }
    public bool PreFilterMessage(ref Message m)
    {
        if(!ready||!Visible||IsDisposed||(m.Msg!=0x020A&&m.Msg!=0x020E)||!RectangleToScreen(ClientRectangle).Contains(Control.MousePosition))return false;
        Control source=Control.FromChildHandle(m.HWnd);bool closedCombo=false;
        // Keep the native dropdown/list's own mouse-wheel behavior.
        for(Control c=source;c!=null;c=c.Parent){if(c is ListView)return false;ComboBox combo=c as ComboBox;if(combo!=null){if(combo.DroppedDown)return false;closedCombo=true;}if(c==this)break;}
        if(FindForm()!=Form.ActiveForm)return false;
        bool across=m.Msg==0x020E||(Control.ModifierKeys&Keys.Shift)!=0||vertical.Maximum==0;
        ScrollRail rail=across?horizontal:vertical;if(rail.Maximum==0)return closedCombo;
        int delta=unchecked((short)((m.WParam.ToInt64()>>16)&0xffff));
        int lines=SystemInformation.MouseWheelScrollLines;if(lines==0)return false;
        int unit=lines<0?(across?viewport.Width:viewport.Height):Math.Max(1,lines)*Math.Max(12,Font.Height);
        int remainder=across?wheelX:wheelY;remainder+=delta;int steps=remainder/120;remainder%=120;if(across)wheelX=remainder;else wheelY=remainder;
        if(steps!=0)rail.SetValue(rail.Value+(m.Msg==0x020E?1:-1)*steps*unit,true);
        return true;
    }
    sealed class ScrollRail : Control
    {
        readonly bool horizontal;
        int value,total,page,grab;bool dragging;
        Color canvas=Color.FromArgb(10,14,21),track=Color.FromArgb(52,61,71),thumb=Color.FromArgb(111,168,220);
        public event EventHandler Changed;
        public int Value{get{return value;}}
        public int Maximum{get{return Math.Max(0,total-page);}}
        int Length{get{return Math.Max(1,horizontal?Width:Height);}}
        int ThumbLength{get{return Math.Min(Length,Math.Max(24,total<=0?Length:(int)((long)Length*page/total)));}}
        int ThumbStart{get{return Maximum==0?0:(int)((long)(Length-ThumbLength)*value/Maximum);}}
        public ScrollRail(bool across){horizontal=across;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable|ControlStyles.ResizeRedraw,true);TabStop=true;AccessibleName=across?"Horizontal scroll":"Vertical scroll";AccessibleRole=AccessibleRole.ScrollBar;}
        public void SetPalette(Color background,Color rail,Color grip){canvas=background;track=rail;thumb=grip;Invalidate();}
        public void SetExtent(int size,int visible){total=size;page=visible;SetValue(value,false);Invalidate();}
        public void SetValue(int next,bool notify){next=Math.Max(0,Math.Min(Maximum,next));if(next==value)return;value=next;Invalidate();if(notify&&Changed!=null)Changed(this,EventArgs.Empty);}
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(canvas);if(Maximum<=0)return;
            int width=horizontal?Height:Width;int middle=Math.Max(0,(width-4)/2);
            using(SolidBrush b=new SolidBrush(track)){if(horizontal)e.Graphics.FillRectangle(b,0,middle,Length,4);else e.Graphics.FillRectangle(b,middle,0,4,Length);}
            using(SolidBrush b=new SolidBrush(thumb)){if(horizontal)e.Graphics.FillRectangle(b,ThumbStart,Math.Max(0,middle-1),ThumbLength,6);else e.Graphics.FillRectangle(b,Math.Max(0,middle-1),ThumbStart,6,ThumbLength);}
        }
        int Coordinate(MouseEventArgs e){return horizontal?e.X:e.Y;}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left||Maximum==0)return;Focus();int pos=Coordinate(e);grab=pos>=ThumbStart&&pos<ThumbStart+ThumbLength?pos-ThumbStart:ThumbLength/2;dragging=true;Capture=true;MoveThumb(pos);}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(dragging)MoveThumb(Coordinate(e));}
        protected override void OnMouseUp(MouseEventArgs e){dragging=false;Capture=false;base.OnMouseUp(e);}
        protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)dragging=false;base.OnMouseCaptureChanged(e);}
        void MoveThumb(int pos){SetValue((int)Math.Round((double)(pos-grab)*Maximum/Math.Max(1,Length-ThumbLength)),true);}
        protected override bool IsInputKey(Keys key){switch(key&Keys.KeyCode){case Keys.Up:case Keys.Down:case Keys.Left:case Keys.Right:case Keys.PageUp:case Keys.PageDown:case Keys.Home:case Keys.End:return true;default:return base.IsInputKey(key);}}
        protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);switch(e.KeyCode){case Keys.Up:case Keys.Left:SetValue(value-32,true);break;case Keys.Down:case Keys.Right:SetValue(value+32,true);break;case Keys.PageUp:SetValue(value-page,true);break;case Keys.PageDown:SetValue(value+page,true);break;case Keys.Home:SetValue(0,true);break;case Keys.End:SetValue(Maximum,true);break;default:return;}e.Handled=true;}
    }
}

public sealed partial class MainForm : Form
{
    bool? characterEditorAvailable;
    void SetCharacterEditorAvailability(bool available)
    {
        if(characterPage==null||characterEditorAvailable==available)return;
        characterEditorAvailable=available;
        characterPage.Enabled=true;SetEditorControls(characterPage,available);
    }
    static void SetEditorControls(Control parent,bool available)
    {
        foreach(Control child in parent.Controls)
        {
            if(child is Button||child is ComboBox||child is TextBox||child is CheckBox)child.Enabled=available;
            else SetEditorControls(child,available);
        }
    }
    void ConfigureBackupColumns()
    {
        if(backupList.Columns.Count!=3||backupList.ClientSize.Width<=0)return;
        int width=backupList.ClientSize.Width;
        int created=Math.Min(220,Math.Max(100,width/4));
        int size=Math.Min(120,Math.Max(64,width/7));
        backupList.Columns[0].Width=Math.Max(100,width-created-size);
        backupList.Columns[1].Width=created;
        backupList.Columns[2].Width=-2; // Native last-column fill, including unused header space.
    }
    void ApplyNativePalette()
    {
        NativePalette.Caption(this,darkMode);NativePalette.List(backupList,darkMode);ConfigureBackupColumns();
    }
}
