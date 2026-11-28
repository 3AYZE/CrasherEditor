using System;
using System.IO;

public sealed class BulkCompletionOptions
{
    public bool IncludeWorkshopSlots = true;
    public bool MaxLevelAndXp = true;
    public bool MaxStats = true;
    public bool MaxConsumables = true;
    public bool GiveGold = true;
    public bool CompleteNormalAndInsane = true;
    public bool UnlockCollections = true;
}

public static class BulkCompletion
{
    public const int OfficialCharacters = 32;
    public const int TotalCharacters = 42;
    public const int RecordSize = 0x30;
    public const int RecordStart = 0x40;
    public const int Level99Xp = 113680;
    public const int GoldTarget = 999999;

    public static int Apply(byte[] data, BulkCompletionOptions options)
    {
        if(data==null)throw new ArgumentNullException("data");
        if(options==null)throw new ArgumentNullException("options");
        if(data.Length<RecordStart+TotalCharacters*RecordSize+4)
            throw new InvalidDataException("Castle Crashers save does not contain all expected character records.");

        if(!options.MaxLevelAndXp && !options.MaxStats && !options.MaxConsumables && !options.GiveGold &&
           !options.CompleteNormalAndInsane && !options.UnlockCollections)
            throw new ArgumentException("Choose at least one bulk edit.");

        int count=options.IncludeWorkshopSlots?TotalCharacters:OfficialCharacters;
        int changedCharacters=0;

        for(int i=0;i<count;i++)
        {
            int o=RecordStart+i*RecordSize;
            byte[] before=new byte[RecordSize];
            Buffer.BlockCopy(data,o,before,0,RecordSize);

            if(options.MaxLevelAndXp)
            {
                data[o+0x01]=98;
                CCSaveCrypto.WriteI32BE(data,o+0x02,Level99Xp);
            }
            if(options.MaxStats)
            {
                data[o+0x08]=25;
                data[o+0x09]=25;
                data[o+0x0A]=25;
                data[o+0x0B]=25;
            }
            if(options.MaxConsumables)
            {
                data[o+0x0F]=9;
                data[o+0x10]=9;
                data[o+0x11]=9;
            }
            if(options.GiveGold && CCSaveCrypto.ReadI32BE(data,o+0x13)<GoldTarget)
                CCSaveCrypto.WriteI32BE(data,o+0x13,GoldTarget);

            if(options.CompleteNormalAndInsane)
            {
                data[o+0x0C]=0xFF;
                data[o+0x0D]=0xFF;
                data[o+0x0E]=0x01;
                data[o+0x17]=0x01;
                data[o+0x18]=0xFF;
                data[o+0x19]=0xFF;
                data[o+0x1A]=0x01;
                data[o+0x12]=0xFF;
                data[o+0x1B]=0xFF;
            }

            if(options.UnlockCollections && i>=4 && i<28)
                data[o]=0x80;

            bool changed=false;
            for(int j=0;j<RecordSize;j++)
                if(before[j]!=data[o+j]) { changed=true; break; }
            if(changed)changedCharacters++;
        }

        if(options.UnlockCollections)
        {
            data[8]=(byte)(data[8]|0xFE);
            for(int i=9;i<=11;i++)data[i]=0xFF;
            data[12]=(byte)(data[12]|0x4E);
            for(int i=18;i<=30;i++)data[i]=0xFF;
        }

        return changedCharacters;
    }

    public static bool ApplySingle(byte[] data,int slot,BulkCompletionOptions options)
    {
        if(data==null)throw new ArgumentNullException("data");
        if(options==null)throw new ArgumentNullException("options");
        if(slot<0||slot>=TotalCharacters)throw new ArgumentOutOfRangeException("slot");
        if(options.UnlockCollections||(!options.IncludeWorkshopSlots&&slot>=OfficialCharacters))
            throw new ArgumentException("Single-character options must not unlock collections or exclude the selected slot.");
        byte[] candidate=(byte[])data.Clone();
        Apply(candidate,options);
        int o=RecordStart+slot*RecordSize;
        bool changed=false;
        for(int i=0;i<RecordSize;i++)if(data[o+i]!=candidate[o+i]){changed=true;break;}
        if(changed)Buffer.BlockCopy(candidate,o,data,o,RecordSize);
        return changed;
    }
}

public static class FreshSaveArchive
{
    static bool Matches(byte[] a,byte[] b)
    {
        if(a==null||b==null||a.Length!=b.Length)return false;
        for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
        return true;
    }
    public static void RecoverMissing(string target,byte[] validated)
    {
        if(String.IsNullOrEmpty(target)||!String.Equals(Path.GetFileName(target),"cc_save.dat",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Invalid save path.");
        if(validated==null||validated.Length==0)throw new ArgumentException("Missing validated save bytes.");
        if(File.Exists(target))throw new IOException("A save already exists; restore from Save Management.");
        string temp=target+".crasher_recover_"+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(FileStream f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(validated,0,validated.Length);f.Flush(true);}
            if(!Matches(File.ReadAllBytes(temp),validated))throw new IOException("Recovery verification failed.");
            File.Move(temp,target); // Fails if a game/cloud process created the destination.
        }
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public static string Archive(string source,byte[] expected)
    {
        if(String.IsNullOrEmpty(source)||!String.Equals(Path.GetFileName(source),"cc_save.dat",StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Select the original cc_save.dat first.");
        if(expected==null||expected.Length==0||!Matches(File.ReadAllBytes(source),expected))
            throw new IOException("Save changed on disk. Refresh and try again.");
        string backup=source+".crasher_backup_fresh_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff",System.Globalization.CultureInfo.InvariantCulture)+"_"+Guid.NewGuid().ToString("N");
        File.Move(source,backup);
        try
        {
            if(!Matches(File.ReadAllBytes(backup),expected))
                throw new IOException("Save changed during archive.");
        }
        catch(Exception ex)
        {
            try { if(!File.Exists(source))File.Move(backup,source); }
            catch(Exception rollback) { throw new IOException("Archive could not be rolled back. Recover the save at: "+backup,rollback); }
            if(File.Exists(backup))throw new IOException("Archive retained at: "+backup,ex);
            throw new IOException("Start New Save cancelled; original restored.",ex);
        }
        return backup;
    }
}
