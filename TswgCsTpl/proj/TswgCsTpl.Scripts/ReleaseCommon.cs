namespace TswgCsTpl.Scripts;

using System.Text.RegularExpressions;
using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// 發版相關命令共用的路徑、參數解析與流程。
///
/// 這裡只放「多個命令都要用」的東西：
/// 版本檔與庫路徑的讀取、命令列參數的解析、把工作轉發給 TswgLib 的管理腳本、
/// 以及按目標發布。單一命令自己的行為留在各自的 Impl 檔。
internal static class ReleaseCommon{

	/// 產品語義版本檔；相對於倉庫根。目前只由發版腳本讀取，尚未接入建置。
	public const str VersionPropsRelPath = "proj/Version.props";

	/// 本地庫路徑屬性的定義檔；相對於倉庫根。
	public const str TswgLibsPropsRelPath = "proj/TswgLibs.props";

	/// TswgLib 管理腳本的檔名；它位於 TswgLib 目錄下。
	/// 腳本已改名，常數名也跟著對齊，避免看名字還以為是舊檔。
	public const str TswgLibScriptName = "TswgLib.csx";

	/// 解析 `--名 值` 與 `-名 值` 兩種寫法；未知參數直接報錯，避免以為傳了其實沒生效。
	public static Dictionary<str, str> ParseOpts(IList<str> Args){
		var Ans = new Dictionary<str, str>(StringComparer.OrdinalIgnoreCase);
		for(var I = 0; I < Args.Count; I++){
			var S = Args[I];
			if(!S.StartsWith("-")){
				throw new ArgumentException($"不認識的參數：{S}");
			}
			var K = S.TrimStart('-');
			if(I + 1 < Args.Count && !Args[I+1].StartsWith("-")){
				Ans[K] = Args[++I];
			}else{
				Ans[K] = "";
			}
		}
		return Ans;
	}

	/// 讀取 XML 屬性檔裏的單一屬性值；找不到回傳 null。
	public static str? ReadXmlValue(str Text, str Key){
		var M = Regex.Match(Text, "<"+Key+">([^<]+)</"+Key+">");
		return M.Success ? M.Groups[1].Value.Trim() : null;
	}

	/// 由 `proj/TswgLibs.props` 解出本機 TswgLib 的絕對路徑。
	/// 產品倉不假設 Ngan 工作區存在，路徑全部由產品倉自己的屬性檔決定。
	public static Pth TswgLibDir(ISCtx Ctx){
		var Props = Ctx.RootDir/TswgLibsPropsRelPath;
		if(!File.Exists(Props.ToString())){
			throw new FileNotFoundException($"找不到本地庫路徑屬性檔：{Props}", Props.ToString());
		}
		var Text = File.ReadAllText(Props.ToString());
		var Raw = ReadXmlValue(Text, "TswgLibsDir")
			?? throw new InvalidOperationException($"屬性檔裏沒有 TswgLibsDir：{Props}");
		// 屬性檔裏通常寫 `$(MSBuildThisFileDirectory)../../../TswgLib`；
		// 這裡用屬性檔所在目錄取代那個屬性，再取絕對路徑。
		Raw = Raw.Replace("$(MSBuildThisFileDirectory)", DirName(Props).ToString()+"/");
		// 模板用的是 `$([MSBuild]::NormalizeDirectory('…'))` 包裝；只取引號裡的路徑。
		var Wrapped = Regex.Match(Raw, @"NormalizeDirectory\('([^']+)'\)");
		if(Wrapped.Success){
			Raw = Wrapped.Groups[1].Value;
		}
		return FullPath((Pth)Raw);
	}

	/// 讀產品語義版本；檔案不存在時回傳空串，由呼叫方決定是否可接受。
	public static str SemVer(ISCtx Ctx){
		var Path = Ctx.RootDir/VersionPropsRelPath;
		if(!File.Exists(Path.ToString())){
			return "";
		}
		var Text = File.ReadAllText(Path.ToString());
		return ReadXmlValue(Text, "ProductSemVer") ?? "";
	}

	/// 建置時刻；固定格式並帶時區，零時區寫 Z。
	public static str MkIsoTime(DateTimeOffset T){
		return T.Offset == TimeSpan.Zero
			? T.ToString("yyyy-MM-ddTHH:mm:ss.fff") + "Z"
			: T.ToString("yyyy-MM-ddTHH:mm:ss.fffzzz");
	}

	/// 把 `win,linux` 這種清單拆開並去空白；空串代表用預設目標。
	public static IList<str> SplitTargets(str Raw){
		if(str.IsNullOrWhiteSpace(Raw)){
			return new List<str>();
		}
		return Raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	/// 轉發給 TswgLib 的管理腳本，輸出「產品倉 + TswgLib」的完整源碼包與清單。
	/// 產品側不自己重寫打包邏輯：它與具體產品無關，只依賴「單一 git 倉庫」這個前提。
	public static async Task RunBundle(
		ISCtx Ctx, Pth Out, str SemVer, bool SkipCheck, CT Ct
	){
		var Script = TswgLibDir(Ctx)/TswgLibScriptName;
		if(!File.Exists(Script.ToString())){
			throw new FileNotFoundException($"找不到 TswgLib 管理腳本：{Script}", Script.ToString());
		}
		var Args = new List<str>{
			Script.ToString(), "--", "Bundle",
			"--product", FullPath(Ctx.RootDir).ToString(),
			"--out", FullPath(Out).ToString(),
		};
		if(!str.IsNullOrWhiteSpace(SemVer)){
			Args.Add("--semver");
			Args.Add(SemVer);
		}
		if(SkipCheck){
			Args.Add("--skip-check");
		}
		// 用 TryCmd 收齊輸出：管理腳本的檢查失敗訊息在 stderr，
		// 若直接讓 Exe 拋，使用者只看到「退出碼 1」，看不到是哪個倉庫髒了。
		var R = await TryCmd("dotnet-script", Args).Text(Ct);
		if(R.Exit.ExitCode != 0){
			var Tail = string.Join('\n', new[]{R.Stdout, R.Stderr}
				.Where(X => !str.IsNullOrWhiteSpace(X))
				.SelectMany(X => X.Split('\n'))
				.Select(X => X.TrimEnd())
				// 子程序的堆疊對使用者沒用，只留錯誤訊息本身。
				.Where(X => !X.StartsWith("   at ") && !X.StartsWith("--- End of stack trace") && X != "Unhandled exception."));
			throw new InvalidOperationException($$"""
				TswgLib 管理腳本失敗（退出碼 {{R.Exit.ExitCode}}）。
				{{Tail}}
				""");
		}
	}

	/// 按目標名稱發布產物；輸出目錄是 `<Out>/<目標名>`，不落在各專案預設的 bin 下。
	public static async Task RunPublish(
		ISCtx Ctx, IList<str> Targets, Pth Out, str Configuration, CT Ct
	){
		foreach(var Target in Targets){
			var Spec = TargetSpec.Get(Target)
				?? throw new ArgumentException($"不認識的目標：{Target}；可用：win、linux、android、server。");
			var Csproj = Ctx.RootDir/Spec.CsprojRelPath;
			var OutDir = Out/Target;
			var Args = new List<str>{
				"publish", Csproj.ToString(),
				"-c", Configuration,
				"-o", FullPath(OutDir).ToString(),
			};
			if(Spec.Rid != null){
				Args.Add("-r");
				Args.Add(Spec.Rid);
			}
			if(Spec.Tfm != null){
				Args.Add("-f");
				Args.Add(Spec.Tfm);
			}
			Echo($"構建 {Target} → {OutDir}");
			await Exe("dotnet", Args, Ct);
		}
	}

	/// 預設目標；模板四個頭全發。
	public static IList<str> DefaultTargets(){
		return ["win", "linux", "android", "server"];
	}
}

/// 一個發布目標：要發布哪個專案、要不要指定執行時識別碼與目標框架。
internal sealed record TargetSpec(str CsprojRelPath, str? Rid, str? Tfm){

	/// 目標名稱到專案的對照。新增前端時在此加一行。
	public static TargetSpec? Get(str Name){
		return Name.ToLowerInvariant() switch{
			"win" => new("proj/Frontend/TswgCsTpl.Windows/TswgCsTpl.Windows.csproj", "win-x64", null),
			"linux" => new("proj/Frontend/TswgCsTpl.Linux/TswgCsTpl.Linux.csproj", "linux-x64", null),
			"android" => new("proj/Frontend/TswgCsTpl.Android/TswgCsTpl.Android.csproj", null, "net11.0-android"),
			"server" => new("proj/TswgCsTpl.Server/TswgCsTpl.Server.csproj", null, null),
			_ => null,
		};
	}
}
