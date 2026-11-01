namespace TswgCsTpl.Linux;

using Microsoft.Extensions.DependencyInjection;
using Tsinswreng.CsCore;
using TswgCsTpl.Infra;
using TswgCsTpl.Infra.Cfg;
using TswgCsTpl.Infra.I18n;
using TswgCsTpl.Infra.Log;
using TswgCsTpl.Ui;

[Doc($$"""
Linux 入口層的依賴注入裝配（程序集 `TswgCsTpl.Linux` → {nameof(DiLinux)}）。

*與 Windows 的差異只有日誌*：Linux 從終端啟動，stdout 就是控制台，故不必另寫檔案。
""")]
public static class DiLinux {
	[Doc("註冊本宿主需要的服務：儲存區、主控台日誌，以及共用的 UI 層。")]
	public static IServiceCollection SetupLinux(
		this IServiceCollection z
	) {
		// 1: 應用儲存區根目錄。桌面取可執行檔所在目錄（與 Windows 同一個實現）。
		z.AddSingleton<I_GetBaseDir>(AppDirBaseDirMgr.Inst);

		// 2: 客戶端配置（雙源）。必須排在 SetupUi 之前——
		//    UI 的默認語言與服務端位址都是從配置讀的。
		AppCfg.Inst.Setup(AppDirBaseDirMgr.Inst);

		// 3: 日誌出口：主控台。
		z.AddAppLog(MkrLogger.Console(App.AppName));

		// 3.5: i18n 來源。排在日誌之後，因為語言包缺失與語言退回都要留痕。
		//      必須早於 SetupUi，界面首次組裝就會取文案。
		AppI18n.Setup(new DirLangPackSrc(AppDirBaseDirMgr.Inst));

		// 4: 共用的 UI 層（內部會先接上共享層的 SetupCore）。
		z.SetupUi();

		return z;
	}
}
