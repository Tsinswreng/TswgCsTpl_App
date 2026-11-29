namespace TswgCsTpl.Scripts;

using Tsinswreng.CsCore;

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
	internal static partial Task Main(ISCtx Ctx, CT Ct);
}
