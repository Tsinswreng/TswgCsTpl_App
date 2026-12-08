namespace TswgCsTpl.Ui.Infra;

using Tsinswreng.CsCore;

[Doc($$"""
把內嵌的版本清單整理成界面要用的形狀。

*為什麼不讓視圖直接讀 {nameof(TswgCsTpl.Infra.Version.ToolBuildInfo)}*：
視圖只該拿「已經排好、已經翻譯過」的字串；空值的退讓、短雜湊的截法、
哪些列該顯示，都是格式決策，集中在這裡才不會散進控件樹。
""")]
public static partial class ToolAppInfo{

	/// 版本字串：清單裡有就用它，沒有就退成 `0.0.0`。
	[Doc(@"#Rtn[給人看的版本號。]")]
	public static partial str MkVersion();

	/// 版本明細：代碼時間、建置時間、倉庫位址、分支、提交，必要時加上標籤與是否有未提交改動。
	[Doc(@"#Rtn[依顯示順序排好的列；標籤已 I18n。]")]
	public static partial IList<DtoVerRow> MkDetailRows();
}
