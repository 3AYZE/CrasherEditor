
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

public sealed partial class MainForm : Form
{
    Button NewActionButton(Control parent,string text,Color color,EventHandler handler){Button b=new PaletteButton();b.Text=text;StyleButton(b,color);b.Click+=handler;parent.Controls.Add(b);return b;}

}
