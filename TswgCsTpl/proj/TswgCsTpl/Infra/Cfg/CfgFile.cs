namespace TswgCsTpl.Infra.Cfg;

using System.Text.Json;
using Tsinswreng.CsCore;
using Tsinswreng.CsCfg;
using Tsinswreng.CsCfg.Json;

[Doc($$"""
配置檔的讀寫門面。

*為何不把流長期開著*：配置檔要能被人和別的程式隨時打開（編輯、備份、`cat`）。
持有一個帶寫權限的 `FileStream` 會讓嚴格的讀取方（例如 `File.ReadAllText`）開不起來，
而且進程崩潰時檔案狀態不明。所以這裡一律「開、用完、關」。

*為何寫入是原子的*：先寫 `*.tmp`，再 `File.Move` 覆蓋。中途失敗最多留下一個孤兒暫存檔，
不會出現半份配置——半份配置比舊配置更難救。

*空檔案與不存在的檔案*：都當成空配置，不拋。首次啟動必然是這兩種情形之一。

#Eg[
	```cs
	var Dict = CfgFile.Read(Path, new JsonDocumentOptions(), ()=> new OrderedDictionary<str, obj?>());
	CfgFile.Write(Path, Dict, new JsonWriterOptions{ Indented = true });
	```
]
""")]
public static class CfgFile {

	[Doc($$"""
	讀一份配置檔。檔案不存在或內容為空時回空字典。
	#Prm[{{nameof(Path)}}][配置檔路徑。]
	#Prm[{{nameof(Opts)}}][解析選項。]
	#Prm[{{nameof(MkDict)}}][造字典的工廠，必須與讀者的 {{nameof(DictCfgReader.MkDict)}} 一致。]
	#Throw[{{nameof(InvalidDataException)}}][根不是對象時。]
	""")]
	public static IDictionary<str, obj?> Read(
		str Path
		,JsonDocumentOptions Opts
		,Func<IDictionary<str, obj?>> MkDict
	) {
		if(!File.Exists(Path)){
			return MkDict();
		}
		// 用 FileShare.ReadWrite 開: 別人正在看這份檔案時也能讀
		using var S = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
		return JsonCfgCodec.ParseObject(S, Opts, MkDict);
	}

	[Doc(@$"同 {nameof(Read)}, 但異步讀檔。")]
	public static async Task<IDictionary<str, obj?>> ReadAsy(
		str Path
		,JsonDocumentOptions Opts
		,Func<IDictionary<str, obj?>> MkDict
		,CT Ct
	) {
		if(!File.Exists(Path)){
			return MkDict();
		}
		using var S = new FileStream(
			Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 4096, useAsync: true
		);
		return await JsonCfgCodec.ParseObjectAsy(S, Opts, MkDict, Ct);
	}

	[Doc($$"""
	整份重寫一份配置檔，原子完成。
	#Prm[{{nameof(Path)}}][配置檔路徑；所在目錄不存在時會建出來。]
	#Prm[{{nameof(Dict)}}][要寫出的整棵配置樹。]
	#Prm[{{nameof(Opts)}}][寫出選項。]
	""")]
	public static nil Write(
		str Path
		,IDictionary<str, obj?> Dict
		,JsonWriterOptions Opts
	) {
		var Tmp = MkTmpPath(Path);
		using(var S = new FileStream(Tmp, FileMode.Create, FileAccess.Write, FileShare.None)){
			JsonCfgCodec.Write(Dict, S, Opts);
		}
		// 覆蓋式搬移: 同一個目錄內搬移是原子操作
		File.Move(Tmp, Path, overwrite: true);
		return NIL;
	}

	[Doc(@$"同 {nameof(Write)}, 但異步寫檔。")]
	public static async Task<nil> WriteAsy(
		str Path
		,IDictionary<str, obj?> Dict
		,JsonWriterOptions Opts
		,CT Ct
	) {
		var Tmp = MkTmpPath(Path);
		await using(var S = new FileStream(
			Tmp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true
		)){
			await JsonCfgCodec.WriteAsy(Dict, S, Opts, Ct);
		}
		File.Move(Tmp, Path, overwrite: true);
		return NIL;
	}

	/// 暫存檔路徑。放同一個目錄是為了讓之後的搬移留在同一個檔案系統內，跨檔案系統的搬移不是原子的。
	private static str MkTmpPath(str Path) {
		var Dir = System.IO.Path.GetDirectoryName(Path);
		if(!str.IsNullOrWhiteSpace(Dir)){
			Directory.CreateDirectory(Dir);
		}
		return Path + ".tmp";
	}
}

