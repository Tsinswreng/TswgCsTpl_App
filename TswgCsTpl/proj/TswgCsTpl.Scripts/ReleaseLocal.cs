namespace TswgCsTpl.Scripts;

using Tsinswreng.CsCore;

/// 完整的本地構建：源碼包、清單、各目標產物一次做完，但不碰遠端。
///
/// 這是「要發一版」時的操作入口。
/// 上傳由 `PublishRelease` 另外做，兩步分開，
/// 這樣本地構建失敗時不會留下半份已經上傳的發布。
///
/// 用法：
/// ```sh
/// dotnet run --project proj/TswgCsTpl.Scripts -- ReleaseLocal
/// dotnet run --project proj/TswgCsTpl.Scripts -- ReleaseLocal -Target win,server -Out D:\out
/// ```
[Doc($$"""
依序做三件事：

1. 寫出完整版本清單與源碼包（`SrcBundle` 的內容）。
2. 按目標發布產物到 `<Out>/artifacts/<目標名>/`。
3. 印出產物位置。

`<Out>` 預設是產品倉的 `dist/`。
""")]
internal static partial class ReleaseLocal{

	/// 執行一次完整本地構建。
	[Doc($$"""
	#Prm[{{nameof(Ctx)}}][腳本上下文；`RootDir` 是產品倉根目錄。]
	""")]
	internal static partial Task Main(ISCtx Ctx, CT Ct);
}
