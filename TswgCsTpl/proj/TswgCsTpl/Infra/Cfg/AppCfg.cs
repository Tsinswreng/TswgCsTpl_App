namespace TswgCsTpl.Infra.Cfg;

using Tsinswreng.CsCore;
using Tsinswreng.CsCfg;
using Tsinswreng.CsCfg.Json;

[Doc($$"""
本應用的客戶端配置門面。

*雙源*：兩份 JSON 配置檔疊在一起，前優先——

1. `App.jsonc`：開發者手寫，只讀。可以不存在，不存在就是空源。
2. `App.Rw.jsonc`：GUI 保存的那份，唯一可寫源。首次啟動時自動建立成空檔案。

*為何要分兩份*：手寫那份要能放註釋、要能原樣留在版本庫裡；而程序存檔是整份重寫，
註釋與排版一定保不住。兩件事放同一份檔案裡必然互相破壞，所以分開。

*同一個鍵兩邊都有時*：只讀那份贏。這正是「出廠設定」該有的樣子，
但代價是 GUI 上改了卻看不出為什麼沒生效——所以 `TryGet` 才會同時吐出命中的源，
設定頁可以據此顯示「此項由配置文件接管」。

*寫入只落 GUI*：`TrySetNoSave` 與 `RmPathNoSave` 都路由到唯一可寫源，
只讀那份在型別上就是 {nameof(JsonCfgReader)}，編譯期就寫不了。

#Eg[
	```cs
	// 宿主在建立容器之前接好; 之後任何地方都能用
	AppCfg.Inst.Setup(AppDirBaseDirMgr.Inst);

	var Lang = AppCfg.Inst.Get(KeysAppCfg.Lang);
	AppCfg.Inst.TrySetNoSave(KeysAppCfg.Lang, "en");
	await AppCfg.Inst.Save(default);
	```
]
""")]
public partial class AppCfg : LayeredCfgAccessor {

	[Doc("全局唯一實例。宿主的 `DiXxx` 在建容器之前呼叫 Setup，之後人人取這一個。")]
	public static AppCfg Inst { get; } = new();

	[Doc("開發者手寫的配置檔名，位於應用儲存區下。可以不存在。")]
	public const str RoCfgFileName = "App.jsonc";

	[Doc("GUI 配置檔的默認檔名；實際位置可被只讀配置的 RwCfgPath 鍵改寫。")]
	public const str DfltRwCfgFileName = "App.Rw.jsonc";

	[Doc(@$"只讀那一份的讀者。Setup 之後才有值；檔案不存在時它就是一個空源，重載回空字典。")]
	public JsonCfgReader? RoCfg { get; set; }

	[Doc(@$"可寫那一份的訪問器。Setup 之後才有值；讀與寫都是每次開檔、用完關檔。")]
	public JsonCfgAccessor? RwCfg { get; set; }

	[Doc(@$"只讀配置檔的實際路徑。Setup 之後才有值，供日誌與診斷顯示。")]
	public str RoCfgPath { get; set; } = "";

	[Doc(@$"可寫配置檔的實際路徑。Setup 之後才有值，供日誌與診斷顯示。")]
	public str RwCfgPath { get; set; } = "";

	[Doc($$"""
	按應用儲存區接上兩個源。宿主各呼叫一次，必須早於任何取配置的地方。

	*只讀那份宣告的路徑會被採用*：可寫配置檔的實際位置由 `RwCfgPath` 鍵決定，
	所以只讀配置要先讀一次。這也是兩份檔案之間唯一的耦合。
	換句話說，`Setup` 之後再改 `RwCfgPath` 這個鍵要重跑 `Setup` 才生效。

	#Prm[{{nameof(BaseDir)}}][應用儲存區根目錄；桌面是執行檔目錄，Android 是外部私有目錄。]
	#Throw[{{nameof(IOException)}}][檔案開不起來時；那屬於部署錯誤，不靜默降級。]
	""")]
	public partial void Setup(I_GetBaseDir BaseDir);
}
