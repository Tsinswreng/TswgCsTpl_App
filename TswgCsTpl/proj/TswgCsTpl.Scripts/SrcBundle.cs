namespace TswgCsTpl.Scripts;

using Tsinswreng.CsCore;

/// 輸出「產品倉 + TswgLib」的完整源碼包與版本清單。
///
/// 這是產品開發者的日常入口：想留一份能重建的源碼快照時跑這一個。
/// 實現全部轉發給 TswgLib 的管理腳本；
/// 產品側不重寫打包邏輯，因為它與具體產品無關，只依賴「單一 git 倉庫」這個前提。
///
/// 用法：
/// ```sh
/// dotnet run --project proj/TswgCsTpl.Scripts -- SrcBundle
/// dotnet run --project proj/TswgCsTpl.Scripts -- SrcBundle -Out D:\out
/// dotnet run --project proj/TswgCsTpl.Scripts -- SrcBundle -SkipCheck
/// ```
[Doc($$"""
把產品倉與 TswgLib 合成一份源碼包，並在旁寫一份版本清單。

產物有兩個：`<產品名>-<語義版本>-src.tar.gz` 與同名的 `.manifest.json`。
壓縮包內是 `<產品名>/`、`TswgLib/<庫目錄>/` 與 `manifest.json`，
只有被 git 追蹤的文件，不含任何 `.git`。

清單記每個倉庫的遠端位址、分支、提交、套件名與建置時刻，
重建時照着清單逐倉切到指定提交即可。
""")]
internal static partial class SrcBundle{

	/// 執行一次源碼打包。
	[Doc($$"""
	#Prm[{{nameof(Ctx)}}][腳本上下文；`RootDir` 是產品倉根目錄，也是要打包的倉庫。]
	#Throw[{{nameof(InvalidOperationException)}}][倉庫有未提交改動或未推送的提交時，除非帶 `-SkipCheck`。]
	""")]
	internal static partial Task Main(ISCtx Ctx, CT Ct);
}
