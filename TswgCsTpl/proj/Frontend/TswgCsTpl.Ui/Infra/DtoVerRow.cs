namespace TswgCsTpl.Ui.Infra;

using Tsinswreng.CsCore;

[Doc(@"版本資訊的一列：左邊是名目、右邊是值。
用一個小 DTO 而不是元組，是因為界面要按名取用，元組的 `Item1`／`Item2` 讀起來不知道是什麼。
")]
public class DtoVerRow{

	[Doc("名目，例如「代碼時間」；已做過 I18n。")]
	public str Label{get;set;} = "";

	[Doc("值，例如提交雜湊或時間字串。")]
	public str Value{get;set;} = "";
}
