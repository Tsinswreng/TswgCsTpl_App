namespace TswgCsTpl.Scripts;

using Tsinswreng.CsCore;
using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// 完整的本地構建：源碼包、清單、各目標產物一次做完，但不碰遠端。
///
/// 這是「要發一版」時的操作入口。
/// 上傳由 `PublishRelease` 另外做，兩步分開，
/// 這樣本地構建失敗時不會留下半份已經上傳的發布。
///
/// 用法：
/// ```sh
/// dotnet run --project proj/TswgCsTpl.Scripts -- ReleaseLocal
/// dotnet run --project proj/TswgCsTpl.Scripts -- ReleaseLocal -Target win,server -Out D:\out
/// ```
///
/// `ReleaseLocal` 的流程實現：先打包，再按目標發布。
[Doc($$"""
依序做三件事：

1. 寫出完整版本清單與源碼包（`SrcBundle` 的內容）。
2. 按目標發布產物到 `<Out>/artifacts/<目標名>/`。
3. 印出產物位置。

`<Out>` 預設是產品倉的 `dist/`。
""")]
internal static partial class ReleaseLocal{

	/// 執行一次完整本地構建。
	[Doc($$"""
	#Prm[{{nameof(Ctx)}}][腳本上下文；`RootDir` 是產品倉根目錄。]
	""")]
	internal static async Task Main(ISCtx Ctx, CT Ct){
		var Opts = ReleaseCommon.ParseOpts(Ctx.Args);
		var Out = Opts.TryGetValue("Out", out var RawOut) ? (Pth)RawOut : Ctx.RootDir/"dist";
		var SemVer = Opts.TryGetValue("SemVer", out var RawVer) ? RawVer : ReleaseCommon.SemVer(Ctx);
		var SkipCheck = Opts.ContainsKey("SkipCheck");
		var Targets = ReleaseCommon.SplitTargets(Opts.TryGetValue("Target", out var T) ? T : "");
		if(Targets.Count == 0){
			Targets = ReleaseCommon.DefaultTargets();
		}
		var Configuration = Opts.TryGetValue("Configuration", out var C) ? C : "Release";

		// step 1: 先出清單與源碼包。放在最前面，是因為它會檢查倉庫是否乾淨；
		// 若先建置才發現倉庫髒，等於白花一次建置時間。
		Echo($"[1/2] 版本清單與源碼包 → {Out}");
		await ReleaseCommon.RunBundle(Ctx, Out, SemVer, SkipCheck, Ct);

		// step 2: 按目標發布。輸出到 Out/artifacts，與源碼包放在同一個發版目錄下。
		Echo($"[2/2] 發布產物：{string.Join(", ", Targets)} → {Out}/artifacts");
		await ReleaseCommon.RunPublish(Ctx, Targets, Out/"artifacts", Configuration, Ct);

		Echo($"完成：{FullPath(Out)}");
		Echo("下一步可用 PublishRelease -Tag <標籤> 上傳；本命令不會碰遠端。");
	}
}
