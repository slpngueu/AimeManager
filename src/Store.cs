using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Row = System.Collections.Generic.Dictionary<string,object>;

class Store {
    internal static readonly UTF8Encoding Utf8 = new UTF8Encoding(false,true);
    internal readonly string FileName, Target, Config;
    readonly JavaScriptSerializer json = new JavaScriptSerializer();
    internal List<Row> Rows = new List<Row>();
    Row root;
    string snapshot;
    public Store(string dir) {
        Config = Path.Combine(dir,"config.json");
        FileName = Path.Combine(dir,"accounts.json");
        var cfg = json.Deserialize<Row>(Read(Config));
        Target = Path.GetFullPath(Path.Combine(dir,(string)cfg["aimeFilePath"]));
        if (!Path.GetFileName(Target).Equals("aime.txt",StringComparison.OrdinalIgnoreCase))
            throw new Exception("请检查 config.json 中的 aimeFilePath，它必须指向 aime.txt。");
        if (File.Exists(FileName)) {
            snapshot=Read(FileName);
            Rows=Parse(snapshot,out root);
        } else root=new Row {{"version",1}};
    }
    static string Read(string path) { return File.ReadAllText(path,Utf8); }
    internal static string Text(Row r,string key) {
        object value;
        return r!=null && r.TryGetValue(key,out value) ? value as string : null;
    }
    static bool Digits(string value) {return Regex.IsMatch(value??"",@"\A[0-9]{20}\z");}
    static void Validate(string name,string number) {
        if (String.IsNullOrWhiteSpace(name)||name.Length>32||name.Any(Char.IsControl))
            throw new Exception("账号名称需为 1 到 32 个字符，不能包含换行或制表符。");
        if (!Digits(number)) throw new Exception("Aime 号必须是 20 位半角数字。");
    }
    static bool Conflict(Row a,Row b) {
        return String.Equals(Text(a,"name"),Text(b,"name"),StringComparison.OrdinalIgnoreCase)
            || Text(a,"aime")==Text(b,"aime") || Text(a,"id")==Text(b,"id");
    }
    List<Row> Parse(string raw,out Row obj) {
        obj=json.Deserialize<Row>(raw);
        object data;
        if(obj==null || !obj.TryGetValue("version",out data)||!Object.Equals(data,1)
            || !obj.TryGetValue("accounts",out data)||!(data is System.Collections.IList))
            throw new Exception("无法识别账号文件或版本。请选择本程序导出的 JSON。");
        var list=new List<Row>();
        foreach(object item in (System.Collections.IList)data) {
            var row=item as Row;
            string name=(Text(row,"name")??"").Trim();
            Validate(name,Text(row,"aime"));
            row["name"]=name;
            if(String.IsNullOrWhiteSpace(Text(row,"id"))) row["id"]=Guid.NewGuid().ToString("N");
            if(list.Any(x=>Conflict(x,row))) throw new Exception("文件内存在重复的名称、Aime 号或 ID。");
            list.Add(row);
        }
        return list;
    }
    static void Atomic(string path,byte[] bytes,bool backup) {
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            File.WriteAllBytes(tmp,bytes);
            if(File.Exists(path)) File.Replace(tmp,path,backup?path+".bak":null);
            else File.Move(tmp,path);
        } finally { if(File.Exists(tmp)) File.Delete(tmp); }
    }
    string Encode(List<Row> rows) {
        var doc=new Row(root);
        doc["accounts"]=rows;
        return json.Serialize(doc);
    }
    void Commit(List<Row> next) {
        string data=Encode(next);
        if((File.Exists(FileName)?Read(FileName):null)!=snapshot)
            throw new IOException("账号文件已被其他程序修改，请重新打开管理器。");
        Atomic(FileName,Utf8.GetBytes(data),true);
        snapshot=data; Rows=next;
    }
    public void Save(Row old,string name,string number) {
        name=name.Trim();
        Validate(name,number);
        var row=old==null?new Row{{"id",Guid.NewGuid().ToString("N")}}:new Row(old);
        row["name"]=name; row["aime"]=number;
        if(Rows.Any(x=>x!=old && Conflict(x,row))) throw new Exception("账号名称或 Aime 号已存在。");
        var next=Rows.ToList();
        if(old==null) next.Add(row); else next[next.IndexOf(old)]=row;
        Commit(next);
    }
    public void Delete(Row row) { Commit(Rows.Where(x=>x!=row).ToList()); }
    public string Import(string path) {
        Row doc;
        var incoming=Parse(Read(path),out doc);
        var next=Rows.ToList();
        foreach(var row in incoming) if(!next.Any(x=>Conflict(x,row))) next.Add(row);
        int count=next.Count-Rows.Count;
        if(count>0) Commit(next);
        return String.Format("已导入 {0} 个账号，跳过 {1} 个重复账号",count,incoming.Count-count);
    }
    public void Export(string path) {
        path=Path.GetFullPath(path);
        if(!Path.GetExtension(path).Equals(".json",StringComparison.OrdinalIgnoreCase)
           || new[]{Target,Config,FileName}.Contains(path,StringComparer.OrdinalIgnoreCase))
            throw new Exception("请另选一个 JSON 文件保存，不能覆盖程序配置或账号库。");
        Atomic(path,Utf8.GetBytes(Encode(Rows)),false);
    }
    static string Extract(byte[] bytes,out int start) {
        start=bytes.Length>=3 && bytes[0]==239 && bytes[1]==187 && bytes[2]==191 ? 3 : 0;
        string s=Utf8.GetString(bytes,start,bytes.Length-start);
        if(!Regex.IsMatch(s,@"\A[0-9]{20}(\r?\n)?\z")) throw new Exception("aime.txt 格式异常，需为 20 位数字。");
        return s.Substring(0,20);
    }
    public string Current() {int n; return Extract(File.ReadAllBytes(Target),out n);}
    public void Switch(Row row) {
        string number=Text(row,"aime");
        if(!Rows.Contains(row)||!Digits(number)) throw new Exception("请选择有效账号。");
        int offset;
        byte[] original=File.ReadAllBytes(Target);
        if(Extract(original,out offset)==number) return;
        // Open exclusively before writing, so a locked file remains untouched.
        using(var file=new FileStream(Target,FileMode.Open,FileAccess.ReadWrite,FileShare.None)) {
            if(file.Length!=original.Length || original.Any(b=>file.ReadByte()!=b))
                throw new IOException("文件已发生变化，请刷新后重试。");
            string backup=Path.Combine(Path.GetDirectoryName(Config),"aime.original.bak");
            if(!File.Exists(backup)) Atomic(backup,original,false);
            try {
                file.Position=offset;
                file.Write(Encoding.ASCII.GetBytes(number),0,20);
                file.Flush(true);
                file.Position=offset;
                if(number.Any(c=>file.ReadByte()!=c)) throw new IOException("写入校验失败。");
            } catch {
                file.Position=0; file.Write(original,0,original.Length); file.Flush(true); throw;
            }
        }
    }
}