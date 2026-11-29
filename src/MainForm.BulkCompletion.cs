using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

public sealed partial class MainForm : Form
{
    Button bulkCompletionButton;
    CheckBox BulkOption(string caption,int y,bool initial,Form parent)
    {
        CheckBox check=new CheckBox();
        check.Text=caption;
        check.Checked=initial;
        check.Location=new Point(22,y);
        check.Size=new Size(464,29);
        check.FlatStyle=FlatStyle.Flat;
        check.BackColor=Surface;
        check.ForeColor=TextPrimary;
        check.Font=new Font("Segoe UI",9.5f);
        parent.Controls.Add(check);
        return check;
    }

    void ShowBulkCompletionDialog()
    {
        EnsureLoaded();
        using(Form dialog=new Form())
        {
            dialog.Text="Max & Complete All";
            dialog.StartPosition=FormStartPosition.CenterParent;
            dialog.AutoScaleMode=AutoScaleMode.Dpi;
            dialog.ClientSize=new Size(522,426);
            dialog.MinimumSize=dialog.MaximumSize=dialog.Size;
            dialog.MaximizeBox=false;
            dialog.MinimizeBox=false;
            dialog.FormBorderStyle=FormBorderStyle.FixedDialog;
            dialog.BackColor=Surface;
            dialog.ForeColor=TextPrimary;
            dialog.Font=new Font("Segoe UI",9f);
            dialog.ShowInTaskbar=false;
            Label title=new Label();
            title.Text="All 42 character slots";
            title.Font=new Font("Segoe UI Semibold",13.5f);
            title.Location=new Point(22,16);
            title.Size=new Size(470,30);
            dialog.Controls.Add(title);
            Label subtitle=new Label();
            subtitle.Text="Choose changes to stage.";
            subtitle.ForeColor=Muted;
            subtitle.Location=new Point(22,51);
            subtitle.Size=new Size(475,26);
            dialog.Controls.Add(subtitle);

            CheckBox level=BulkOption("Level 99 + XP",84,true,dialog);
            CheckBox stats=BulkOption("Stats: 25",118,true,dialog);
            CheckBox items=BulkOption("Consumables: 9 each",152,true,dialog);
            CheckBox gold=BulkOption("Gold: at least 999,999",186,true,dialog);
            CheckBox progress=BulkOption("Normal + Insane completion",220,true,dialog);
            CheckBox collections=BulkOption("Unlock characters, weapons, orbs and key items",254,true,dialog);

            Label note=new Label();
            note.Text="Workshop assignments and equipped gear stay unchanged.";
            note.ForeColor=Muted;
            note.Location=new Point(22,298);
            note.Size=new Size(474,48);
            dialog.Controls.Add(note);

            Button cancel=new PaletteButton();
            cancel.Text="Cancel";
            cancel.Location=new Point(253,363);cancel.Size=new Size(110,40);
            cancel.DialogResult=DialogResult.Cancel;
            cancel.BackColor=HeaderButton;cancel.ForeColor=HeaderText;
            cancel.FlatStyle=FlatStyle.Flat;cancel.FlatAppearance.BorderSize=0;
            dialog.Controls.Add(cancel);
            Button stage=new PaletteButton();
            stage.Text="Stage Changes";
            stage.Location=new Point(374,363);stage.Size=new Size(126,40);
            stage.DialogResult=DialogResult.OK;
            stage.BackColor=Accent;stage.ForeColor=Color.White;
            stage.FlatStyle=FlatStyle.Flat;stage.FlatAppearance.BorderSize=0;
            dialog.Controls.Add(stage);
            dialog.AcceptButton=stage;dialog.CancelButton=cancel;
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;

            BulkCompletionOptions options=new BulkCompletionOptions();
            options.IncludeWorkshopSlots=true;
            options.MaxLevelAndXp=level.Checked;
            options.MaxStats=stats.Checked;
            options.MaxConsumables=items.Checked;
            options.GiveGold=gold.Checked;
            options.CompleteNormalAndInsane=progress.Checked;
            options.UnlockCollections=collections.Checked;
            if(!options.MaxLevelAndXp&&!options.MaxStats&&!options.MaxConsumables&&!options.GiveGold&&!options.CompleteNormalAndInsane&&!options.UnlockCollections)
                throw new InvalidOperationException("Select at least one option.");

            byte[] updated=(byte[])session.Plain.Clone();
            int changed=BulkCompletion.Apply(updated,options);
            int targetCount=BulkCompletion.TotalCharacters;
            if(!BytesEqual(updated,session.Plain) && !Confirm("Stage changes for "+targetCount+" slots?\n"+changed+" character records change. No disk write yet."))return;
            if(BytesEqual(updated,session.Plain))
            {
                SetStatus("All selected values are already set. No changes staged.");
                return;
            }
            int selected=SelectedIndex;
            session.Plain=updated;
            ClearMaxAllCharacterSnapshot();
            PopulateList();
            SelectCharacter(selected);
            UpdateDetails();
            MarkPending("Bulk edit staged: "+changed+" character records",true);
        }
    }

    void StartNewSave()
    {
        EnsureLoaded();
        if(HasPendingChanges()||HasInvalidVisibleInputs())
            throw new InvalidOperationException("Apply or discard pending edits first.");
        if(!Confirm("Start a new game save?\n\nAll progress, characters and unlocks will start fresh. The current save will be archived, not deleted.\n\nClose Castle Crashers and disable Steam Cloud for it before continuing."))return;
        string backup=FreshSaveArchive.Archive(session.Path,session.OriginalEncrypted);
        session=null;committedPlain=null;pendingDangerous=false;
        MessageBox.Show(this,"Old save archived. Open the game to start fresh, or select the archive in Load Save to recover it.\n\nKeep Steam Cloud off until the new save is verified.\n\nBackup: "+backup,"Start New Save",MessageBoxButtons.OK,MessageBoxIcon.Information);
        Close();
    }
    Panel BuildFreshSaveCard()
    {
        Panel card=NewCard(0,0,820,86);
        card.Controls.Add(NewSectionTitle("Start New Save",16,12));
        Label desc=NewMutedLabel("Archive current save and start fresh.",16,44);
        card.Controls.Add(desc);
        Button action=NewActionButton(card,"Start New Save",Danger,delegate{TryUiAction(StartNewSave);});
        ConfigureButton(action,"Start New Save",620,22,180,42);
        action.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        freshSaveButton=action;action.Enabled=session!=null;
        return card;
    }
    Button freshSaveButton;
    Panel BuildBulkCompletionCard()
    {
        Panel card=NewCard(0,0,820,86);
        Label header=NewSectionTitle("Bulk editor",16,12);
        card.Controls.Add(header);
        Label description=NewMutedLabel("Max all 42 character slots.",16,44);
        description.AutoSize=false;description.AutoEllipsis=true;description.Size=new Size(582,28);
        card.Controls.Add(description);
        Button action=NewActionButton(card,"MAX && Complete All",Accent,delegate{TryUiAction(ShowBulkCompletionDialog);});
        ConfigureButton(action,"MAX && Complete All",620,22,180,42);
        action.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        bulkCompletionButton=action;action.Enabled=session!=null;
        return card;
    }
}
