namespace TswgCsTpl.Scripts;

using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// `PublishRelease` 的流程實現：整理上傳檔案，再呼叫 `gh`。
internal static partial class PublishRelease{

	internal static async partial Task Main(ISCtx Ctx, CT Ct){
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
