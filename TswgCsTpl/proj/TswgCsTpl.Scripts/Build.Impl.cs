namespace TswgCsTpl.Scripts;

using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// `Build` 的流程實現；目標表與發布細節在 `ReleaseCommon` 裡。
internal static partial class Build{

	internal static async partial Task Main(ISCtx Ctx, CT Ct){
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
