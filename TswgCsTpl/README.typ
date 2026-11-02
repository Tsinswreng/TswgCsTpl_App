#import "@preview/tsinswreng-auto-heading:0.1.0": auto-heading
#let H = auto-heading

#H[模板用法][

```sh
dotnet script Init.csx <NewProjectName>
```

Init.csx 會一次完成：

- 把 TswgCsTpl 換成 <NewProjectName>（命名空間與專案名，含目錄/檔案/sln）
- 刪除模板自帶的 .git
- 重新 git init

維護腳本

proj/TswgCsTpl.Scripts 是模板附帶的維護腳本項目：

- dispatcher：`Program.cs` 依首個引數分派到各命令
- 上下文：dispatcher 統一建立 `ISCtx`（`RootDir`、`Tfm`）傳給子命令
- 命令直接跑 `TswgCsTpl.Test` 專案，不依賴專案名

已內建命令

- `Test`：以 `dotnet run` 直接運行 TswgCsTpl.Test（非 AOT 的快速驗證）
- `TestAotWin`：以 win-x64 NativeAOT 發布 TswgCsTpl.Test 後運行發布物
- `GenAppJsonCtx`：掃描 `IAppSerializable` 的實現者，重寫
  `proj/TswgCsTpl/Tsinswreng.SrcGen/TswgCsTpl.Gen.g.cs`（見「JSON 序列化與源碼生成」章）。
  改了 DTO／實體／強類型 Id 之後手動跑一次。

用法（在模板根目錄）：
```sh
dotnet run --project proj/TswgCsTpl.Scripts/TswgCsTpl.Scripts.csproj -- Test
dotnet run --project proj/TswgCsTpl.Scripts/TswgCsTpl.Scripts.csproj -- TestAotWin
dotnet run --project proj/TswgCsTpl.Scripts/TswgCsTpl.Scripts.csproj -- GenAppJsonCtx
```

在 Scripts 專案內新增命令時：

- 新增 `Xxx.cs`（partial class + `partial Task Main(ISCtx Ctx, CT Ct)` 聲明）與 `Xxx.Impl.cs`（實現）
- 在 `Program.cs` 的 switch 與 PrintUsage 中加入分派


]


#H[設計說明][
項目一般分成 庫項目 和 業務項目 兩種。
庫項目沒甚麼好說的。
這裏主要說 業務項目

#H[依賴注入][
	#H[全局依賴注入源][
		必須要有一個全局的類 叫 Di。
		見#link("TswgCsTpl/proj/TswgCsTpl/Di.cs")。
		`Di.SvcProvider`即整個項目最源頭的服務提供源。
		設計的理由:
		- 作爲全局的統一`SvcProvider`源
		- 方便在[不方便構造函數注入]的場合使用`Di.GetRSvc<>()`獲取依賴, 寫法簡便
	]

	#H[依賴注入裝配][
		依賴注入裝配統一寫到一處
		
		例:
```cs
namespace TswgCsTpl.Ui;

public static class DiUi{
	public static IServiceCollection SetupUi(
		this IServiceCollection z
	){
		z.AddTransient<VmAddWord>();
		z.AddTransient<VmLearnWords>();
		z.AddTransient<VmLoginRegister>();
		...
	}
}
```
每個需要配DI的程序集都寫。
如 是`TswgCsTpl.Windows`就定義`DiWindows`

		本模板的對應:
		+ `TswgCsTpl`（共享層）→ `DiCore.SetupCore`（I18n 門面、型別元資料）
		+ `TswgCsTpl.Server` → `DiServer.SetupServer`（ORM、倉儲、用戶領域服務）
		+ `TswgCsTpl.Ui` → `DiUi.SetupUi`（內部先呼叫 `SetupCore`）
		+ 四個宿主 → `DiWindows`／`DiLinux`／`DiAndroid`／`DiBrowser`，各自 `SetupXxx`；
		入口的 `MkServices` 只剩「`new ServiceCollection()` ＋ `Svc.SetupXxx()` ＋ `BuildServiceProvider()`」

		寫法就是傳統的 `this IServiceCollection z` 擴展方法, 不是 `extension(...)` 塊;
		回傳同一個集合以便串接。
	]
]

#H[日誌][
	在每個項目中定義一個`AppLog`作爲日誌門面
	```cs
	public class AppLog:DelegatingLogger {
		public static AppLog Inst => field??=new AppLog();
	}
	```
	其中`DelegatingLogger`是`ILogger`子類型,
	來自`Tsinswreng.CsLog`
	在程序入口處爲`AppLog.Inst`初始化。
	然後`AddSingleton<ILogger>(AppLog.Inst)`,
	方便依賴注入時就注入ILogger,
	不方便依賴注入時就直接調用全局可用的`AppLog.Inst`。
	優先用便攜的擴展方法 在`AppLogExtn`中,
	不用每次都`.Inst`。

	各宿主的內層實現:
	+ Windows: `MkrLogger.ConsoleEtFile`
	（主控台 ＋ 檔案雙寫。桌面是 WinExe, 雙擊啟動時沒有終端,
	故從終端跑能當場看到、雙擊啟動則留下 `logs/<應用名>.log` 事後查。
	參照 `Ngan.Dict` 的 Console ＋ File 雙 sink; 本模板不引入 Serilog,
	用 `AddConsole()` ＋ 自製 `FileLoggerProvider` 達到同樣效果）
	+ Android: `AndroidLogger`（logcat, 固定 tag 便於單獨過濾）
	+ Linux／Browser: `MkrLogger.Console`（標準輸出; WASM 下 stdout 被導向開發者工具）

	共用基礎依賴（CsSql／CsKeyNode／CsErr／CsI18n／CsRefl／CsU128Id）與強類型 Id 的
	源生成器、模板, 一律寫在 `proj/Directory.Build.props`, 各 csproj 不再重複聲明。
]

#H[異常與標籤約定][
	用 `Tsinswreng.CsErr`庫。
	參見
	- KeysErr
	- AppErrTags

	+ 默認＝公開可見的業務異常：`ErrNode.Mk` 造出的鍵不帶標籤，前端會翻成文案給用戶看
	+ 只有「不可示人」的情況才自己加 `AppErrTags.Private`／`AppErrTags.SysErr`；
	`GlobalErrHandler` 會把帶這兩個標籤的錯換成 `Error/Common/UnknownErr`，詳情只進日誌
	+ 新增錯誤鍵分組時，父節點要用 `ErrRoot.Node`，*不要*用 `KeysErr._Root`：
	分組類初始化時讀外層類的成員會觸發外層類初始化，而外層類初始化又要讀 `KeysErr.All`（內含分組成員），
	CLR 不允許重入，`All` 就會永久帶着 null。根搬到獨立類型 `ErrRoot` 就是為了斷開這個環
]

#H[界面文案與譯文][
	待完善
]

#H[基本存儲區路徑][
	對于[不運行在瀏覽器環境中]的程序,
	要爲應用儲存區目錄做抽像:
	#link("TswgCsTpl/proj/TswgCsTpl/Common/I_GetBaseDir.cs")

	實現參考:
	+ 桌面（可執行檔所在目錄）:
	#link("TswgCsTpl/proj/TswgCsTpl/Common/AppDirBaseDirMgr.cs")
	+ Android（應用的外部私有目錄）:
	#link("TswgCsTpl/proj/Frontend/TswgCsTpl.Android/ExternalFilesBaseDirMgr.cs")
	+ Browser（沒有檔案系統, 明確拋出）:
	#link("TswgCsTpl/proj/TswgCsTpl/Common/NoBaseDirMgr.cs")

	四個入口都要在建立容器時把它註冊進容器,
	否則 `Di.GetRSvc<I_GetBaseDir>()` 會直接拋。
]

#H[基 遠端Api Url][
```cs
public partial interface I_GetBaseUrl {
	public str GetBaseUrl();
}
```
與`I_GetBaseDir`近似
]

#H[JSON 序列化與源碼生成][
	`Infra/Json/AppJson.cs`
	+ 可序列化標記：`proj/TswgCsTpl/Common/Json/IAppSerializable.cs`
	實現它 ＝ 這個型別要能被 JSON 源生成器認識。打在公共介面上（`IPoBase`、`IIdUInt128`）比逐個類打更省。
	+ 生成：`proj/TswgCsTpl.Scripts` 的 `GenAppJsonCtx`——用 Roslyn（MSBuildWorkspace）載入
	`proj/TswgCsTpl/TswgCsTpl.csproj`，掃標記接口的實現者，產出
	`proj/TswgCsTpl/Tsinswreng.SrcGen/TswgCsTpl.Gen.g.cs`（`[JsonSerializable]` ＋ 轉換器清單）。
	+ 執行期：`AppJsonCtx`（選項 ＋ 轉換器掛載）、`AppJson`（靜態門面，`AppJson.Inst`）、
	
	#H[怎麼用][
		+ 需要序列化／反序列化：注入 `IJsonSerializer`（`DiCore.SetupCore` 已註冊），
		拿不到注入的場合用 `AppJson.Inst`；兩者是*同一個實例*。
		+ 加了新的 DTO／實體／強類型 Id：先讓它實現 `IAppSerializable`（或掛到已打標記的介面上），
		再跑一次生成器：
		`dotnet run --project proj/TswgCsTpl.Scripts -- GenAppJsonCtx`
	]
 
	#H[兩個踩過的坑][
		+ *靜態初始化順序*：`AppJsonCtx.WireOptions` 不能寫成靜態字段初始化器去讀
		`AppJsonCtx.Default`——生成檔裡的 `Default` 可能還沒初始化，拿到 null 後
		`TypeInfoResolver` 就靜默變 null，JIT 下一切正常（退回反射）、AOT 下才炸。
		現寫法 `=> field ??=` 延遲到第一次使用，並在建構期檢查 resolver 非 null、否則直接拋。
		+ *STJ 有兩份選項表面*：生成期的 `[JsonSourceGenerationOptions]`（在生成檔裡）與
		運行期的 `WireOptions` 是兩份獨立配置，兩邊不一致時同一個型別走不同路徑會寫出不同結果。
		改一處就要同改另一處，生成檔裡那段註釋也寫了同樣的提醒。
	]
]


	#H[全局可用符號][
	確保以下符號不需要額外引用其他命名空間就能直接使用:
	- `Di`
	- `AppLog`
	- `Todo`
	- `KeysErr`
	要麼就置于根命名空間的直接子層(在本項目中即`TswgCsTpl`),
	要麼就用`global using`實現。
	目前 `Tsinswreng.CsErr` 走全域 using（`proj/TypeAlias.cs` 與 `Frontend/GlobalUsing.cs`），故拋錯處只寫 `KeysErr.X.ToErr(...)` 即可。
]
]
