namespace TswgCsTpl.Ui.Infra;

using TswgCsTpl.Infra.Version;
using Tsinswreng.CsCore;

/// `ToolAppInfo` 的流程實現。
public static partial class ToolAppInfo{

	public static partial str MkVersion(){
		var Product = ToolBuildInfo.GetProduct();
		var Ver = Product.SemVer.Trim();
		// 清單沒嵌好時給一個看得出「沒有」的值，而不是空白，
		// 免得界面上一片空白、分不清是版本為空還是標籤沒渲染。
		return string.IsNullOrWhiteSpace(Ver) ? "0.0.0" : Ver;
	}

	public static partial IList<DtoVerRow> MkDetailRows(){
		var Man = ToolBuildInfo.Get();
		var Product = ToolBuildInfo.GetProduct();
		var Ans = new List<DtoVerRow>();

		AddIf(Ans, "代碼時間", Product.CommittedAt);
		AddIf(Ans, "建置時間", Man.GeneratedAt);
		AddIf(Ans, "倉庫位址", Product.GitUrl);
		AddIf(Ans, "分支", MkBranch(Product.Branch));
		AddIf(Ans, "提交", MkShortCommit(Product.Commit));
		AddIf(Ans, "標籤", Product.Tag ?? "");
		if(Product.Dirty){
			Ans.Add(new DtoVerRow{ Label = Todo.I18n("未提交改動"), Value = Todo.I18n("有") });
		}
		return Ans;
	}

	/// 只有真的有值才加一列：空字串在界面上只會變成一條沒有內容的空行。
	static void AddIf(IList<DtoVerRow> Rows, str Label, str Value){
		if(string.IsNullOrWhiteSpace(Value)){
			return;
		}
		Rows.Add(new DtoVerRow{ Label = Todo.I18n(Label), Value = Value.Trim() });
	}

	/// 分離頭部記的是 `HEAD`，顯示時翻成人話。
	static str MkBranch(str Raw){
		if(string.IsNullOrWhiteSpace(Raw)){
			return "";
		}
		return str.Equals(Raw, "HEAD", StringComparison.Ordinal)
			? Todo.I18n("（分離頭部）")
			: Raw;
	}

	/// 提交只顯示前七位：全碼留給清單，界面上不需要。
	static str MkShortCommit(str Raw){
		if(string.IsNullOrWhiteSpace(Raw)){
			return "";
		}
		return Raw.Length <= 7 ? Raw : Raw[..7];
	}
}
