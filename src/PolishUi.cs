using System;
using System.Drawing;
using System.Windows.Forms;

public sealed partial class MainForm : Form
{
    bool navigationReset;
    string acceptedSearch="";
    int acceptedFilter;

    bool ResolveInvalidNavigation()
    {
        if(!HasInvalidVisibleInputs())return true;
        if(!Confirm("Discard invalid input? Valid staged changes will be kept."))return false;
        ClearDraftInputsSilent();UpdatePendingUi();return true;
    }
    void SearchChanged()
    {
        if(navigationReset)return;
        if(!ResolveInvalidNavigation())
        {
            navigationReset=true;try{searchBox.Text=acceptedSearch;searchBox.SelectionStart=searchBox.Text.Length;}finally{navigationReset=false;}return;
        }
        acceptedSearch=searchBox.Text;PopulateList();
    }
    void FilterChanged()
    {
        if(navigationReset)return;
        if(!ResolveInvalidNavigation())
        {
            navigationReset=true;try{characterFilter.SelectedIndex=acceptedFilter;}finally{navigationReset=false;}UpdateFilterAppearance();return;
        }
        acceptedFilter=characterFilter.SelectedIndex;PopulateList();UpdateFilterAppearance();
    }
    void HighlightStagedFields()
    {
        int idx=SelectedIndex;
        bool available=session!=null&&committedPlain!=null&&idx>=0&&idx<CharacterRecordCount;
        CharacterData current=available?ReadCharacter(session.Plain,idx):null;
        CharacterData saved=available?ReadCharacter(committedPlain,idx):null;
        foreach(var entry in edits)
        {
            bool modified=available&&DisplayValue(current,entry.Key)!=DisplayValue(saved,entry.Key);
            Label label;
            if(summary.TryGetValue(entry.Key,out label))label.ForeColor=modified?GoodTextColor:TextPrimary;
            entry.Value.BackColor=!IsDraftFieldValid(entry.Key,entry.Value.Text)?InvalidInput:InputSurface;
        }
    }
    static int DisplayValue(CharacterData c,string key)
    {
        switch(key){case "Level":return c.Level;case "XP":return c.XP;case "Gold":return c.Gold;case "Strength":return c.Strength;case "Defense":return c.Defense;case "Magic":return c.Magic;case "Agility":return c.Agility;case "Potions":return c.Potions;case "Bombs":return c.Bombs;case "Sandwiches":return c.Sandwiches;default:throw new ArgumentException("Unknown field", "key");}
    }
}
