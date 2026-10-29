namespace TswgCsTpl.Server.Infra.Cfg;

using Tsinswreng.CsCore;
using Tsinswreng.CsCfg;
using Tsinswreng.CsCfg.Json;

[Doc($$"""
服務端的配置門面。

*單源*：只有 `ServerCfg.jsonc` 一份，落在執行檔目錄。
服務端的配置由運維改檔案，不經程序寫入，所以沒有可寫源——
`TrySetNoSave` 與 `RmPathNoSave` 在這一層一律回 false，`Save` 是 no-op。

*為何仍然是 {nameof(LayeredCfgAccessor)}*：形狀與客戶端保持一致，
日後要加「環境變量源」或「密鑰源」時只是多一個 `AddSrc`，接口與呼叫方都不用改。

*沒有 Microsoft.Extensions.Configuration*：ASP.NET 自帶那套配置在本服務端不使用，
`ServerCfg.jsonc` 就是唯一來源。好處是取值能區分「沒有這個鍵」與「明確設成 null」，
壞處是環境變量不會自動覆蓋，要就自己給源。

#Eg[
	```cs
	// Program 在建立 WebApplication 之前接好
	ServerCfg.Inst.Setup(AppContext.BaseDirectory);

	var Port = ServerCfg.Inst.Get(KeysServerCfg.Http.Port);
	```
]
""")]
public partial class ServerCfg : LayeredCfgAccessor {

	[Doc("全局唯一實例。由 `Program` 在建容器之前 Setup；設定前取用只會得到空源（全走默認值）。")]
	public static ServerCfg Inst { get; set; } = new();

	[Doc("配置檔名；位於執行檔目錄。")]
	public const str CfgFileName = "ServerCfg.jsonc";

	[Doc(@$"唯一的讀者。Setup 之後才有值；檔案不存在時它是一個空源，全走鍵上宣告的默認值。")]
	public JsonCfgReader? Cfg { get; set; }

	[Doc(@$"配置檔的實際路徑。Setup 之後才有值，供日誌與診斷顯示。")]
	public str CfgPath { get; set; } = "";

	[Doc($$"""
	接上配置源。
	#Prm[{{nameof(BaseDir)}}][配置檔所在目錄；服務端用執行檔目錄，不用當前工作目錄。]
	#Throw[{{nameof(IOException)}}][檔案開不起來時；那屬於部署錯誤，不靜默降級。]
	""")]
	public partial void Setup(str BaseDir);

	[Doc($$"""
	組 PostgreSQL 連接串。集中在一處，免得連接串字符串散落各處。
	#Rtn[Npgsql 可用的連接串。]
	""")]
	public partial str PgConnStr();
}
