namespace TswgCsTpl.Scripts;

using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// `SrcBundle` 的流程實現；實際打包由 TswgLib 的管理腳本完成。
internal static partial class SrcBundle{

	internal static async partial Task Main(ISCtx Ctx, CT Ct){
		var Opts = ReleaseCommon.ParseOpts(Ctx.Args);
		// 預設輸出到產品倉的 dist/；那是約定俗成的本地產物目錄，通常已在 .gitignore 裡。
		var Out = Opts.TryGetValue("Out", out var RawOut) ? (Pth)RawOut : Ctx.RootDir/"dist";
		var SemVer = Opts.TryGetValue("SemVer", out var RawVer) ? RawVer : ReleaseCommon.SemVer(Ctx);
		// 檢查是預設行為；要打包一份「帶本地改動」的臨時快照時才關掉。
		var SkipCheck = Opts.ContainsKey("SkipCheck");

		Echo($"源碼打包：{Ctx.RootDir} → {Out}");
		if(str.IsNullOrWhiteSpace(SemVer)){
			Echo("警告：proj/Version.props 裡沒有 ProductSemVer，檔名不含版本號。");
		}
		await ReleaseCommon.RunBundle(Ctx, Out, SemVer, SkipCheck, Ct);
	}
}
