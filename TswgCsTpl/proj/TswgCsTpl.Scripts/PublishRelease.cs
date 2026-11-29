namespace TswgCsTpl.Scripts;

using Tsinswreng.CsCore;
using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// 把 `ReleaseLocal` 的產物上傳到產品倉的 GitHub Release。
///
/// 只上傳，不建置。要發一版就依次跑 `ReleaseLocal` 與本命令。
/// 之所以拆成兩步：本地構建失敗時不至於留下半份已上傳的發布。
///
/// 用法：
/// ```sh
/// dotnet run --project proj/TswgCsTpl.Scripts -- PublishRelease -Tag v0.1.0
/// dotnet run --project proj/TswgCsTpl.Scripts -- PublishRelease -Tag v0.1.0 -Draft
/// dotnet run --project proj/TswgCsTpl.Scripts -- PublishRelease -Tag v0.1.0 -DryRun
/// ```
///
/// `PublishRelease` 的流程實現：整理上傳檔案，再呼叫 `gh`。
[Doc($$"""
把發版目錄裡的源碼包、清單與各目標產物上傳到 GitHub Release。

上傳前會把每個 `<Out>/artifacts/<目標名>/` 打成一個 tar.gz，
全部集中到 `<Out>/upload/`，再交給 `gh release create`。
需要本機已安裝並登入 `gh`。

`-DryRun` 只印出將要執行的命令，不實際呼叫 `gh`。
""")]
internal static partial class PublishRelease{

	/// 執行一次上傳。
	[Doc($$"""
	#Prm[{{nameof(Ctx)}}][腳本上下文；`RootDir` 是產品倉根目錄，用來推導產品名。]
	#Throw[{{nameof(ArgumentException)}}][沒有給 `-Tag`，或發版目錄裡缺源碼包。]
	""")]
	internal static async Task Main(ISCtx Ctx, CT Ct){
		var Opts = ReleaseCommon.ParseOpts(Ctx.Args);
		if(!Opts.TryGetValue("Tag", out var Tag) || str.IsNullOrWhiteSpace(Tag)){
			throw new ArgumentException("PublishRelease 需要 -Tag <標籤>，例如 -Tag v0.1.0");
		}
		var Out = Opts.TryGetValue("Out", out var RawOut) ? (Pth)RawOut : Ctx.RootDir/"dist";
		var Title = Opts.TryGetValue("Title", out var RawTitle) && !str.IsNullOrWhiteSpace(RawTitle) ? RawTitle : Tag;
		var Draft = Opts.ContainsKey("Draft");
		var DryRun = Opts.ContainsKey("DryRun");
		var Product = BaseName(Ctx.RootDir).ToString();

		var SrcTar = FindOne(Out, "*-src.tar.gz")
			?? throw new FileNotFoundException($"發版目錄裡找不到源碼包：{Out}");
		var Manifest = FindOne(Out, "*-src.manifest.json")
			?? throw new FileNotFoundException($"發版目錄裡找不到版本清單：{Out}");

		// step 1: 把各目標的產物目錄各打成一個 tar.gz，集中到 upload/ 下。
		// GitHub Release 只收檔案，不收目錄，故必須先打包。
		var Upload = Out/"upload";
		if(!IsDir(Upload)){
			await Mkdir(Upload, Ct);
		}
		var Files = new List<str>();
		var Artifacts = Out/"artifacts";
		if(IsDir(Artifacts)){
			foreach(var Dir in LsDir(Artifacts).OrderBy(X => X.ToString(), StringComparer.Ordinal)){
				var Target = BaseName(Dir).ToString();
				var Pack = Upload/($"{Product}-{Tag}-{Target}.tar.gz");
				if(!DryRun){
					await Exe("tar", ["-czf", Pack.ToString(), "-C", Dir.ToString(), "."], Ct);
				}
				Files.Add(Pack.ToString());
			}
		}
		if(!DryRun){
			await Cp(SrcTar, Upload/BaseName(SrcTar), Ct);
			await Cp(Manifest, Upload/BaseName(Manifest), Ct);
		}
		Files.Add((Upload/BaseName(SrcTar)).ToString());
		Files.Add((Upload/BaseName(Manifest)).ToString());

		// step 2: 呼叫 gh。--generate-notes 讓 GitHub 依提交自動生成說明，省得手寫。
		var Args = new List<str>{"release", "create", Tag};
		Args.AddRange(Files);
		Args.Add("--title");
		Args.Add(Title);
		Args.Add("--generate-notes");
		if(Draft){
			Args.Add("--draft");
		}

		if(DryRun){
			Echo("dry run：");
			Echo("gh " + string.Join(' ', Args.Select(QuoteIfNeeded)));
			return;
		}
		await Exe("gh", Args, Ct);
		Echo($"已上傳：{Tag}（{Files.Count} 個檔案）");
	}

	/// 用簡單模式找第一個符合的檔；發版目錄裡同類檔案只該有一個。
	private static Pth? FindOne(Pth Dir, str Pattern){
		foreach(var F in LsFile(Dir, new LsOptions())){
			var Name = BaseName(F).ToString();
			if(Pattern.StartsWith("*") && Name.EndsWith(Pattern.Substring(1), StringComparison.Ordinal)){
				return F;
			}
			if(Name == Pattern){
				return F;
			}
		}
		return null;
	}

	/// 參數含空白時才加引號，方便把要執行的命令原樣貼出去重跑。
	private static str QuoteIfNeeded(str S){
		return S.Contains(' ') ? "\"" + S + "\"" : S;
	}
}
