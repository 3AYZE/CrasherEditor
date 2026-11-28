using System;
using System.IO;

static class BulkCompletionTests
{
    static int tests;
    static void Check(bool condition,string message)
    {
        tests++;
        if(!condition)throw new Exception(message);
    }
    static int Record(int slot) { return 0x40+slot*0x30; }
    static bool Equal(byte[] a,byte[] b)
    {
        if(a.Length!=b.Length)return false;
        for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
        return true;
    }
    static void VerifyFull()
    {
        byte[] data=new byte[0x850];
        data[Record(0)+6]=66;
        data[Record(0)+7]=18;
        data[Record(41)]=0;
        CCSaveCrypto.WriteI32BE(data,Record(41)+0x13,5000000);
        data[0x824]=0xAB;
        int changed=BulkCompletion.Apply(data,new BulkCompletionOptions());
        Check(changed==42,"All 42 slots should change.");
        for(int i=0;i<42;i++)
        {
            int o=Record(i);
            Check(data[o+1]==98,"Level must be 99.");
            Check(CCSaveCrypto.ReadI32BE(data,o+2)==BulkCompletion.Level99Xp,"XP must match Level 99.");
            for(int j=8;j<=11;j++)Check(data[o+j]==25,"All four stats capped at 25.");
            for(int j=15;j<=17;j++)Check(data[o+j]==9,"All consumables maxed.");
            Check(CCSaveCrypto.ReadI32BE(data,o+0x13)>=BulkCompletion.GoldTarget,"Gold cannot decrease.");
            Check(data[o+0x0C]==255&&data[o+0x0D]==255&&data[o+0x0E]==1,"Normal progress complete.");
            Check(data[o+0x18]==255&&data[o+0x19]==255&&data[o+0x1A]==1,"Insane progress complete.");
            Check(data[o+0x12]==255&&data[o+0x17]==1&&data[o+0x1B]==255,"Skulls/relics complete.");
            if(i>=4&&i<28)Check(data[o]==0x80,"Unlock official slots.");
        }
        Check(data[Record(0)+6]==66&&data[Record(0)+7]==18,"Do not change equipped gear.");
        Check(data[Record(41)]==0,"Do not change custom-slot assignment/unlock byte.");
        Check(CCSaveCrypto.ReadI32BE(data,Record(41)+0x13)==5000000,"Preserve larger gold balance.");
        Check(data[0x824]==0xAB,"Preserve unrelated trailing save data.");
        Check(data[8]==0xFE&&data[9]==255&&data[12]==0x4E&&data[30]==255,"Profile unlock bytes.");
        byte[] snapshot=(byte[])data.Clone();
        Check(BulkCompletion.Apply(data,new BulkCompletionOptions())==0,"Repeat apply should change no records.");
        Check(Equal(data,snapshot),"Repeat apply should be idempotent.");
    }
    static void VerifyOfficialOnly()
    {
        byte[] data=new byte[0x850];
        for(int i=0;i<data.Length;i++)data[i]=(byte)(i%131);
        byte[] before=(byte[])data.Clone();
        BulkCompletionOptions options=new BulkCompletionOptions();
        options.IncludeWorkshopSlots=false;
        BulkCompletion.Apply(data,options);
        for(int i=32;i<42;i++)
            for(int j=0;j<0x30;j++)Check(data[Record(i)+j]==before[Record(i)+j],"Official-only must preserve Workshop slots.");
    }
    static void VerifySelective()
    {
        byte[] data=new byte[0x850];
        byte[] before=(byte[])data.Clone();
        BulkCompletionOptions options=new BulkCompletionOptions();
        options.MaxLevelAndXp=false;options.MaxStats=false;options.GiveGold=false;options.MaxConsumables=false;options.UnlockCollections=false;
        BulkCompletion.Apply(data,options);
        Check(data[Record(0)+0x0C]==255&&data[Record(0)+0x18]==255,"Progress-only option applies.");
        Check(data[Record(0)+1]==before[Record(0)+1],"Progress-only preserves level.");
        Check(data[8]==before[8],"Progress-only preserves profile unlocks.");
        Check(data[Record(0)+8]==before[Record(0)+8],"Progress-only preserves skills.");
        Check(CCSaveCrypto.ReadI32BE(data,Record(0)+0x13)==0,"Progress-only preserves gold.");
    }
    static void VerifyAllWorkshopSlots()
    {
        byte[] data=new byte[0x850];
        for(int i=0;i<data.Length;i++)data[i]=(byte)(i%97);
        byte[] before=(byte[])data.Clone();
        BulkCompletion.Apply(data,new BulkCompletionOptions());
        for(int i=32;i<42;i++)
        {
            int o=Record(i);
            Check(data[o+1]==98,"Every Workshop slot reaches Level 99 by default.");
            Check(CCSaveCrypto.ReadI32BE(data,o+2)==BulkCompletion.Level99Xp,"Workshop XP matches level.");
            for(int j=8;j<=11;j++)Check(data[o+j]==25,"Workshop combat stats maxed.");
            for(int j=15;j<=17;j++)Check(data[o+j]==9,"Workshop consumables maxed.");
            Check(data[o+0x0C]==255&&data[o+0x18]==255,"Workshop progression completed.");
            for(int j=0;j<0x30;j++)
                if(j==0||j==6||j==7||j>=0x1C)Check(data[o+j]==before[o+j],"Workshop assignment, gear and unrelated bytes preserved.");
        }
    }
    static void VerifyStatsOnly()
    {
        byte[] data=new byte[0x850];int o=Record(0);data[o+1]=10;
        CCSaveCrypto.WriteI32BE(data,o+2,500);
        BulkCompletionOptions options=new BulkCompletionOptions();
        options.MaxLevelAndXp=false;options.MaxConsumables=false;options.GiveGold=false;
        options.CompleteNormalAndInsane=false;options.UnlockCollections=false;
        BulkCompletion.Apply(data,options);
        Check(data[o+1]==10&&CCSaveCrypto.ReadI32BE(data,o+2)==500,"Stats-only preserves Level and XP.");
        for(int j=8;j<=11;j++)Check(data[o+j]==25,"Stats-only maxes all four stats.");
    }
    static void VerifyCryptoRoundTrip()
    {
        byte[] data=new byte[0x850];
        BulkCompletion.Apply(data,new BulkCompletionOptions());
        CCSaveCrypto.WriteU32LE(data,data.Length-4,CCSaveCrypto.Checksum(data,data.Length-4));
        CCSaveCrypto crypto=new CCSaveCrypto(new byte[]{1,2,3,4,5,6,7,8});
        byte[] encrypted=crypto.Encrypt(data);byte[] decoded=crypto.Decrypt(encrypted);
        Check(Equal(data,decoded),"Synthetic encrypted save round trip.");
        Check(CCSaveCrypto.ReadU32LE(decoded,decoded.Length-4)==CCSaveCrypto.Checksum(decoded,decoded.Length-4),"Round-trip checksum.");
    }
    static void VerifyFreshSaveArchive()
    {
        string dir=Path.Combine(Path.GetTempPath(),"CrasherArchiveTest_"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string source=Path.Combine(dir,"cc_save.dat");
            byte[] original=new byte[]{1,2,3,4,5,6,7,8};
            File.WriteAllBytes(source,original);
            bool rejected=false;
            try{FreshSaveArchive.Archive(source,new byte[]{0});}catch(IOException){rejected=true;}
            Check(rejected&&Equal(File.ReadAllBytes(source),original),"Stale snapshot rejected without altering save.");
            string backup=FreshSaveArchive.Archive(source,original);
            Check(!File.Exists(source)&&File.Exists(backup),"Old save moved, not deleted.");
            Check(Equal(File.ReadAllBytes(backup),original),"Archive preserves every original byte.");
            Check(Path.GetFileName(backup).StartsWith("cc_save.dat.crasher_backup_"),"Archive discoverable by backup list.");
            FreshSaveArchive.RecoverMissing(source,File.ReadAllBytes(backup));
            Check(Equal(File.ReadAllBytes(source),original)&&Equal(File.ReadAllBytes(backup),original),"Recover missing save without deleting archive.");
            bool overwriteRejected=false;
            try{FreshSaveArchive.RecoverMissing(source,new byte[]{9});}catch(IOException){overwriteRejected=true;}
            Check(overwriteRejected&&Equal(File.ReadAllBytes(source),original),"Recovery never overwrites a new save.");
            byte[] fresh=new byte[]{8,7,6,5,4,3,2,1};File.WriteAllBytes(source,fresh);
            string backup2=FreshSaveArchive.Archive(source,fresh);
            Check(backup!=backup2&&Equal(File.ReadAllBytes(backup),original)&&Equal(File.ReadAllBytes(backup2),fresh),"Repeat archives never overwrite an earlier save.");
        }
        finally{Directory.Delete(dir,true);}
    }
    static void VerifySingleCharacter()
    {
        byte[] data=new byte[0x850];
        const int slot=41;
        int o=Record(slot);
        data[o+6]=66;data[o+7]=18;data[o]=0x32;data[8]=7;data[0x824]=0xAB;
        byte[] before=(byte[])data.Clone();
        BulkCompletionOptions options=new BulkCompletionOptions();
        options.MaxLevelAndXp=true;options.MaxStats=true;options.MaxConsumables=true;
        options.GiveGold=false;options.CompleteNormalAndInsane=false;options.UnlockCollections=false;
        Check(BulkCompletion.ApplySingle(data,slot,options),"Single-slot edit reports a change.");
        Check(data[o+1]==98&&CCSaveCrypto.ReadI32BE(data,o+2)==BulkCompletion.Level99Xp,"Workshop level and XP maxed.");
        Check(data[o+8]==25&&data[o+15]==9,"Single-slot stats and items maxed.");
        Check(data[o]==before[o]&&data[o+6]==before[o+6]&&data[o+7]==before[o+7],"Assignment and equipment preserved.");
        for(int i=0;i<data.Length;i++)if(i<o||i>=o+BulkCompletion.RecordSize)Check(data[i]==before[i],"No bytes outside selected record change.");
        Check(!BulkCompletion.ApplySingle(data,slot,options),"Single-slot edit is idempotent.");
        options.UnlockCollections=true;bool rejected=false;
        try{BulkCompletion.ApplySingle(data,slot,options);}catch(ArgumentException){rejected=true;}
        Check(rejected,"Single-slot edit rejects profile collection changes.");
    }
    static void VerifyGuards()
    {
        bool threw=false;
        try {BulkCompletion.Apply(new byte[10],new BulkCompletionOptions());}catch(InvalidDataException){threw=true;}
        Check(threw,"Reject undersized saves.");
        threw=false;
        BulkCompletionOptions options=new BulkCompletionOptions();
        options.MaxLevelAndXp=options.MaxStats=options.MaxConsumables=options.GiveGold=options.CompleteNormalAndInsane=options.UnlockCollections=false;
        try {BulkCompletion.Apply(new byte[0x850],options);}catch(ArgumentException){threw=true;}
        Check(threw,"Reject empty selection.");
    }
    static int Main()
    {
        try
        {
            VerifyFull();VerifyOfficialOnly();VerifySelective();VerifyAllWorkshopSlots();VerifyStatsOnly();VerifyCryptoRoundTrip();VerifyFreshSaveArchive();VerifySingleCharacter();VerifyGuards();
            Console.WriteLine("BulkCompletionTests: "+tests+" checks PASSED");
            return 0;
        }
        catch(Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
