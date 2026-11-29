namespace TswgCsTpl.Scripts;

using Tsinswreng.CsCore;
using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// 按目標發布產物，輸出到指定目錄。
///
/// 目標是產物而不是專案：`win`、`linux`、`android`、`server`。
/// 可一次指定多個，例如 `-Target win,android`；不指定就四個全發。
/// 輸出落在 `<Out>/<目標名>/`，不落在各專案預設的 bin 下，
/// 免得一次發多個目標時互相蓋掉。
///
/// 用法：
/// ```sh
/// dotnet run --project proj/TswgCsTpl.Scripts -- Build
/// dotnet run --project proj/TswgCsTpl.Scripts -- Build -Target win,server
/// dotnet run --project proj/TswgCsTpl.Scripts -- Build -Target android -Out D:\out
/// ```
///
/// `Build` 的流程實現；目標表與發布細節在 `ReleaseCommon` 裡。
[Doc($$"""
逐個目標執行 `dotnet publish`，輸出到 `<Out>/<目標名>/`。

不生成版本清單，也不打包源碼；那兩件事屬於 `SrcBundle`。
要一次做完本地全部步驟，用 `ReleaseLocal`。
""")]
internal static partial class Build{

	/// 按目標發布。
	[Doc($$"""
	#Prm[{{nameof(Ctx)}}][腳本上下文；`RootDir` 用來定位各專案。]
	#Throw[{{nameof(ArgumentException)}}][目標名不認識。]
	""")]
	internal static async Task Main(ISCtx Ctx, CT Ct){
		var Opts = ReleaseCommon.ParseOpts(Ctx.Args);
		var RawTargets = Opts.TryGetValue("Target", out var T) ? T : "";
		var Targets = ReleaseCommon.SplitTargets(RawTargets);
		if(Targets.Count == 0){
			Targets = ReleaseCommon.DefaultTargets();
		}
		var Out = Opts.TryGetValue("Out", out var RawOut) ? (Pth)RawOut : Ctx.RootDir/"dist/artifacts";
		var Configuration = Opts.TryGetValue("Configuration", out var C) ? C : "Release";

		Echo($"發布目標：{string.Join(", ", Targets)} → {Out}");
		await ReleaseCommon.RunPublish(Ctx, Targets, Out, Configuration, Ct);
	}
}
