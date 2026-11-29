
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

public sealed partial class MainForm : Form
{
    void BuildBackupsTab(){TabPage page=CreateTab("Save Management");TableLayoutPanel layout=CreatePageLayout(page);Panel protectedBar=NewCallout(0,0,820,62,"BACKUPS","Backups are created automatically before writes. Restoring also creates a safety copy first.",Good,Color.FromArgb(239,249,241));Panel intro=NewCard(0,0,820,74);intro.Controls.Add(NewSectionTitle("Automatic Backups",16,10));backupInfo.Text="Load a save to view backups.";backupInfo.ForeColor=Muted;backupInfo.Tag="MutedText";backupInfo.AutoSize=false;backupInfo.AutoEllipsis=true;backupInfo.Size=new Size(786,26);backupInfo.Location=new Point(17,40);backupInfo.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;intro.Controls.Add(backupInfo);AddFullRow(layout,intro,74);backupList.View=View.Details;backupList.FullRowSelect=true;backupList.HideSelection=false;backupList.MultiSelect=false;backupList.SmallImageList=listRowSpacer;backupList.Font=new Font("Segoe UI",9.0f);backupList.Columns.Add("Backup",430);backupList.Columns.Add("Created",220);backupList.Columns.Add("Size",120);backupList.SizeChanged+=delegate{ConfigureBackupColumns();};backupList.HandleCreated+=delegate{NativePalette.List(backupList,darkMode);ConfigureBackupColumns();};AddFullRow(layout,backupList,300);Panel actions=NewCard(0,0,820,112);Button latest=NewActionButton(actions,"Restore Latest",Good,delegate{TryUiAction(RestoreLatestBackup);});ConfigureButton(latest,"Restore Latest",16,18,128,38);Button restore=NewActionButton(actions,"Restore Selected",Warn,delegate{TryUiAction(RestoreSelectedBackup);});ConfigureButton(restore,"Restore Selected",154,18,140,38);Button refreshBackups=NewActionButton(actions,"Refresh",Accent,delegate{TryUiAction(RefreshBackups);});ConfigureButton(refreshBackups,"Refresh",304,18,92,38);Button del=NewActionButton(actions,"Delete Selected",Danger,delegate{TryUiAction(DeleteSelectedBackup);});ConfigureButton(del,"Delete Selected",406,18,146,38);Label legend=NewMutedLabel("Restore or delete the selected backup.",16,74);AddFullRow(layout,actions,70);AddFullRow(layout,BuildFreshSaveCard(),86);}
}
