using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

public sealed partial class MainForm : Form
{
    TabPage characterPage;
    readonly List<Button> collectionActions=new List<Button>();

    void BuildCharacterPage()
    {
        characterPage=CreateTab("Character");
        TableLayoutPanel layout=CreatePageLayout(characterPage);
        Panel header=NewCard(0,0,820,78);
        selectedName.Font=new Font("Segoe UI Semibold",15f);
        PlaceLabel(header,selectedName,18,9,430,28,"PrimaryText");
        PlaceLabel(header,selectedState,18,40,430,25,"MutedText");
        selectedName.Anchor=selectedState.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        ConfigureButton(toggleButton,"Toggle Lock",470,21,140,36);StyleButton(toggleButton,Accent);
        toggleButton.Anchor=AnchorStyles.Top|AnchorStyles.Right;toggleButton.Click+=delegate{TryUiAction(ToggleUnlock);};header.Controls.Add(toggleButton);
        ConfigureButton(workshopNameButton,"Name Custom Slot",620,21,182,36);StyleButton(workshopNameButton,NeutralButton);
        workshopNameButton.Anchor=AnchorStyles.Top|AnchorStyles.Right;workshopNameButton.Click+=delegate{TryUiAction(EditWorkshopSlotName);};header.Controls.Add(workshopNameButton);
        // Existing refresh code updates the status summary even though the header now shows it.
        summary["Unlocked"]=new Label();summary["Unlocked"].Visible=false;header.Controls.Add(summary["Unlocked"]);
        AddFullRow(layout,header,78);

        Panel stats=NewCard(0,0,400,368);stats.Controls.Add(NewSectionTitle("Stats",16,10));
        AddFieldHeadings(stats,37);
        string[] keys={"Level","XP","Gold","Strength","Defense","Magic","Agility"};
        for(int i=0;i<keys.Length;i++)CompactField(stats,keys[i],52+32*i);
        PlaceLabel(stats,balanceStateLabel,16,277,368,20,"PrimaryText");
        PlaceLabel(stats,balancePointsLabel,16,298,368,20,"MutedText");
        balanceStateLabel.Anchor=balancePointsLabel.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        ConfigureButton(balanceCharacterButton,"Balance",16,325,116,32);StyleButton(balanceCharacterButton,Accent);
        balanceCharacterButton.Click+=delegate{TryUiAction(BalanceCharacter);};stats.Controls.Add(balanceCharacterButton);
        Button max=NewActionButton(stats,"Max Character",Accent,delegate{TryUiAction(ShowCompactMaxDialog);});ConfigureButton(max,"Max Character",140,325,124,32);
        Button clear=NewActionButton(stats,"Clear Inputs",NeutralButton,delegate{TryUiAction(ClearInputs);});ConfigureButton(clear,"Clear Inputs",272,325,112,32);
        Panel items=NewCard(0,0,400,368);items.Controls.Add(NewSectionTitle("Items & Equipment",16,10));
        AddFieldHeadings(items,37);
        CompactField(items,"Potions",52);CompactField(items,"Bombs",84);CompactField(items,"Sandwiches",116);
        items.Controls.Add(NewSectionTitle("Equipment",16,166));
        AddCompactEquipment(items,weaponCombo,"Weapon",weaponCurrentLabel,199);
        AddCompactEquipment(items,petCombo,"Animal Orb",petCurrentLabel,270);
        AddFullRow(layout,NewTwoColumnRow(stats,items),368);

        Panel normal=CompactProgressMode(false),insane=CompactProgressMode(true);
        AddFullRow(layout,NewTwoColumnRow(normal,insane),184);
        Panel completion=NewCard(0,0,820,88);
        completion.Controls.Add(NewSectionTitle("Progress details",16,10));
        PlaceLabel(completion,progressPrereqSummary,16,35,572,46,"MutedText");
        progressPrereqSummary.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        Button complete=NewActionButton(completion,"Complete Character",Accent,delegate{TryUiAction(ShowCompactCompletionDialog);});
        ConfigureButton(complete,"Complete Character",620,25,182,38);complete.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        AddFullRow(layout,completion,88);
    }

    void PlaceLabel(Control parent,Label label,int x,int y,int width,int height,string role)
    {
        label.AutoSize=false;label.AutoEllipsis=true;label.Location=new Point(x,y);label.Size=new Size(width,height);
        label.Tag=role;label.ForeColor=role=="MutedText"?Muted:TextPrimary;parent.Controls.Add(label);
    }
    void AddFieldHeadings(Panel card,int y)
    {
        card.Controls.Add(NewMutedLabel("Current",132,y));card.Controls.Add(NewMutedLabel("Edit",256,y));
    }
    void CompactField(Panel card,string key,int y)
    {
        Label label=NewMutedLabel(key,16,y+5);card.Controls.Add(label);
        Label value=new Label();value.Text="—";value.TextAlign=ContentAlignment.MiddleLeft;
        PlaceLabel(card,value,132,y,116,26,"PrimaryText");summary[key]=value;
        TextBox tb=new TextBox();tb.Location=new Point(256,y+2);tb.Size=new Size(128,25);
        tb.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;tb.BackColor=InputSurface;tb.ForeColor=TextPrimary;
        tb.BorderStyle=BorderStyle.FixedSingle;tb.Tag="Input";tb.AccessibleName=key;
        tb.TextChanged+=delegate{StageTextField(key,tb);};card.Controls.Add(tb);edits[key]=tb;
    }
    void AddCompactEquipment(Panel card,ComboBox combo,string caption,Label current,int y)
    {
        card.Controls.Add(NewMutedLabel(caption,16,y));
        PlaceLabel(card,current,160,y-2,224,22,"MutedText");current.TextAlign=ContentAlignment.MiddleRight;
        current.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        combo.DropDownStyle=ComboBoxStyle.DropDownList;combo.Location=new Point(16,y+24);combo.Size=new Size(368,28);
        combo.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;combo.AccessibleName=caption;
        combo.SelectedIndexChanged+=delegate{StageEquipmentSelection();};card.Controls.Add(combo);
    }
    Panel CompactProgressMode(bool insane)
    {
        Panel card=NewCard(0,0,400,184);string mode=insane?"Insane":"Normal";
        card.Controls.Add(NewSectionTitle(mode+" Progress",16,10));
        ComboBox combo=insane?insaneProgressCombo:normalProgressCombo;
        combo.DropDownStyle=ComboBoxStyle.DropDownList;combo.Location=new Point(16,40);combo.Size=new Size(368,28);
        combo.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;combo.AccessibleName=mode+" checkpoint";
        combo.SelectedIndexChanged+=delegate{UpdateProgressPreview();};card.Controls.Add(combo);
        Label preview=insane?insaneProgressPreview:normalProgressPreview;
        PlaceLabel(card,preview,16,73,368,64,"SecondaryText");preview.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        Button button=insane?insaneProgressApplyButton:progressApplyButton;
        ConfigureButton(button,"Stage "+mode,16,143,146,32);StyleButton(button,Good);
        if(insane)button.Click+=delegate{TryUiAction(ApplySafeInsaneProgress);};else button.Click+=delegate{TryUiAction(ApplySafeNormalProgress);};
        card.Controls.Add(button);return card;
    }
    Form CompactDialog(string title,int height)
    {
        Form d=new Form();d.Text=title;d.StartPosition=FormStartPosition.CenterParent;d.ClientSize=new Size(420,height);
        d.AutoScaleMode=AutoScaleMode.Dpi;d.FormBorderStyle=FormBorderStyle.FixedDialog;d.MaximizeBox=false;d.MinimizeBox=false;
        d.ShowInTaskbar=false;d.Font=Font;d.BackColor=Surface;d.ForeColor=TextPrimary;d.Shown+=delegate{NativePalette.Caption(d,darkMode);};return d;
    }
    Button DialogAction(Form d,string title,Color color,int x,int y,int width,DialogResult result)
    {
        Button b=new PaletteButton();ConfigureButton(b,title,x,y,width,34);StyleButton(b,color);b.DialogResult=result;d.Controls.Add(b);return b;
    }
    CheckBox CompactChoice(Form d,string title,int y,bool initial)
    {
        CheckBox c=new CheckBox();c.Text=title;c.Checked=initial;c.Location=new Point(18,y);c.Size=new Size(384,27);
        c.ForeColor=TextPrimary;c.BackColor=Surface;c.FlatStyle=FlatStyle.Flat;d.Controls.Add(c);return c;
    }
    void ShowCompactMaxDialog()
    {
        EnsureLoaded();int idx=SelectedIndex;CharacterOffset(idx);
        if(HasInvalidVisibleInputs())throw new InvalidOperationException("Fix invalid inputs first.");
        using(Form d=CompactDialog("Max Character",230))
        {
            CheckBox level=CompactChoice(d,"Level 99 + XP",15,false),stats=CompactChoice(d,"Stats: 25",50,true);
            CheckBox items=CompactChoice(d,"Consumables: 9 each",85,true),gold=CompactChoice(d,"Gold: at least 999,999",120,false);
            Button cancel=DialogAction(d,"Cancel",NeutralButton,188,174,100,DialogResult.Cancel);
            Button stage=DialogAction(d,"Stage",Accent,300,174,102,DialogResult.OK);d.CancelButton=cancel;d.AcceptButton=stage;
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            if(!level.Checked&&!stats.Checked&&!items.Checked&&!gold.Checked){SetStatus("No options selected.");return;}
            BulkCompletionOptions options=new BulkCompletionOptions();options.IncludeWorkshopSlots=true;
            options.MaxLevelAndXp=level.Checked;options.MaxStats=stats.Checked;options.MaxConsumables=items.Checked;
            options.GiveGold=gold.Checked;options.CompleteNormalAndInsane=false;options.UnlockCollections=false;
            if(!BulkCompletion.ApplySingle(session.Plain,idx,options)){SetStatus("Selected values already maxed.");return;}
            ClearDraftInputsSilent();PopulateList();SelectCharacter(idx);UpdateDetails();MarkPending("Character max staged",false);
        }
    }
    void ShowCompactCompletionDialog()
    {
        EnsureLoaded();CharacterOffset(SelectedIndex);
        using(Form d=CompactDialog("Complete Character",144))
        {
            d.Controls.Add(NewMutedLabel("Choose a completion mode.",18,14));
            DialogAction(d,"Normal",Accent,18,54,116,DialogResult.Yes);
            DialogAction(d,"Normal + Insane",Good,142,54,156,DialogResult.OK);
            Button cancel=DialogAction(d,"Cancel",NeutralButton,306,54,96,DialogResult.Cancel);d.CancelButton=cancel;
            DialogResult result=d.ShowDialog(this);if(result==DialogResult.Yes)CompleteNormal();else if(result==DialogResult.OK)CompleteInsane();
        }
    }

    void BuildCompactProfilePage()
    {
        TabPage page=CreateTab("Profile");TableLayoutPanel layout=CreatePageLayout(page);
        AddFullRow(layout,BuildBulkCompletionCard(),86);
        Panel card=NewCard(0,0,820,296);card.Controls.Add(NewSectionTitle("Collections",16,12));
        card.Controls.Add(NewMutedLabel("Local save only",16,35));
        card.Controls.Add(NewMutedLabel("Official Characters",16,73));
        PlaceLabel(card,characterBulkStatus,190,68,250,30,"MutedText");characterBulkStatus.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        ConfigureCollectionButton(card,characterBulkButton,"Unlock All",Accent,510,65,delegate{TryUiAction(UnlockAllCharacters);},false);
        ConfigureCollectionButton(card,maxAllCharactersButton,"Lock All",Danger,660,65,delegate{TryUiAction(LockAllCharacters);},false);
        CollectionRow(card,"Weapons",111,UnlockAllWeapons,LockAllWeapons);
        CollectionRow(card,"Animal Orbs",157,UnlockAllPets,LockAllPets);
        CollectionRow(card,"Key Items",203,EnableKeyItems,DisableKeyItems);
        AddFullRow(layout,card,296);
        Panel all=NewCard(0,0,820,66);all.Controls.Add(NewSectionTitle("All collections",16,23));
        Button unlock=new PaletteButton(),lockButton=new PaletteButton();
        ConfigureCollectionButton(all,unlock,"Unlock All",Good,510,16,delegate{TryUiAction(UnlockEverything);},true);
        ConfigureCollectionButton(all,lockButton,"Lock All",Danger,660,16,delegate{TryUiAction(ForceLockEverything);},true);
        AddFullRow(layout,all,66);
    }
    void CollectionRow(Panel card,string title,int y,Action unlock,Action lockAction)
    {
        card.Controls.Add(NewMutedLabel(title,16,y+8));
        ConfigureCollectionButton(card,new PaletteButton(),"Unlock All",Accent,510,y,delegate{TryUiAction(unlock);},true);
        ConfigureCollectionButton(card,new PaletteButton(),"Lock All",Danger,660,y,delegate{TryUiAction(lockAction);},true);
    }
    void ConfigureCollectionButton(Panel card,Button b,string title,Color color,int x,int y,EventHandler handler,bool track)
    {
        ConfigureButton(b,title,x,y,142,34);StyleButton(b,color);b.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        b.Click+=handler;b.Enabled=false;card.Controls.Add(b);if(track)collectionActions.Add(b);
    }
    void SetCollectionAvailability(bool loaded){foreach(Button b in collectionActions)b.Enabled=loaded;}
}
