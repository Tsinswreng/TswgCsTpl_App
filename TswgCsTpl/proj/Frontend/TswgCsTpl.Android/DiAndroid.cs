namespace TswgCsTpl.Android;

using Microsoft.Extensions.DependencyInjection;
using Tsinswreng.CsCore;
using TswgCsTpl.Infra;
using TswgCsTpl.Infra.Cfg;
using TswgCsTpl.Infra.Log;

[Doc($$"""
Android 入口層的依賴注入裝配（程序集 `TswgCsTpl.Android` → {nameof(DiAndroid)}）。

*與桌面兩頭的差異*：儲存區是應用的外部私有目錄（`GetExternalFilesDir`，不需權限、卸載即清），
日誌進 logcat（固定 tag 便於 `adb logcat -s` 單獨過濾）。
""")]
public static class DiAndroid {
	[Doc("註冊本宿主需要的服務：外部私有儲存區、logcat 日誌，以及共用的 UI 層。")]
	public static IServiceCollection SetupAndroid(
		this IServiceCollection z
	) {
		// 1: 儲存區根目錄。Context 由 Application 建構子交給了 ExternalFilesBaseDirMgr。
		z.AddSingleton<I_GetBaseDir>(ExternalFilesBaseDirMgr.Inst);

		// 2: 客戶端配置（雙源）。必須排在 SetupUi 之前——
		//    UI 的默認語言與服務端位址都是從配置讀的。
		//    配置檔落在外部私有目錄，卸載即清，故首次啟動必然是空檔案。
		AppCfg.Inst.Setup(ExternalFilesBaseDirMgr.Inst);

		// 3: 日誌出口：logcat。tag 用全名寫出，避免與 Android 的命名空間混淆。
		z.AddAppLog(new AndroidLogger(TswgCsTpl.Ui.App.AppName));

		// 3.5: i18n 來源。語言包落在外部私有目錄下的 Languages，
		//      與配置檔同一個根，卸載即清。必須早於 SetupUi。
		TswgCsTpl.Infra.I18n.AppI18n.Setup(
			new TswgCsTpl.Infra.I18n.DirLangPackSrc(ExternalFilesBaseDirMgr.Inst)
		);

		// 4: 共用的 UI 層（內部會先接上共享層的 SetupCore）。
		TswgCsTpl.Ui.DiUi.SetupUi(z);

		return z;
	}
}
