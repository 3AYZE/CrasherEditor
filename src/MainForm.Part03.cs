
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

public sealed partial class MainForm : Form
{
    TableLayoutPanel NewTwoColumnRow(Control left, Control right)
    {
        TableLayoutPanel row = new TableLayoutPanel(); row.ColumnCount=2; row.RowCount=1; row.Margin=Padding.Empty; row.Padding=Padding.Empty; row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50f)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50f)); row.RowStyles.Add(new RowStyle(SizeType.Percent,100f)); left.Dock=DockStyle.Fill; right.Dock=DockStyle.Fill; left.Margin=new Padding(0,0,7,0); right.Margin=new Padding(7,0,0,0); row.Controls.Add(left,0,0); row.Controls.Add(right,1,0); return row;
    }
    TableLayoutPanel NewThreeColumnRow(Control a,Control b,Control c)
    {
        TableLayoutPanel row=new TableLayoutPanel(); row.ColumnCount=3; row.RowCount=1; row.Margin=Padding.Empty; row.Padding=Padding.Empty; row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.33f)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.34f)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.33f)); row.RowStyles.Add(new RowStyle(SizeType.Percent,100f)); a.Dock=b.Dock=c.Dock=DockStyle.Fill; a.Margin=new Padding(0,0,7,0); b.Margin=new Padding(7,0,7,0); c.Margin=new Padding(7,0,0,0); row.Controls.Add(a,0,0); row.Controls.Add(b,1,0); row.Controls.Add(c,2,0); return row;
    }
}
