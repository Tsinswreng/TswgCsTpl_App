namespace TswgCsTpl.I18nPack;

using Tsinswreng.CsCore;
using Tsinswreng.CsI18n;

[Doc($$"""
本專案的全部語言包。

*為何是實例清單、不是字串清單*：語言清單只該有一份，而語言包本身就是清單的一項。
清單由 {{nameof(All)}} 推導，故不會出現「清單寫了卻沒有譯文」或「有譯文卻漏在清單外」這種分裂。
加一種語言＝`Langs/` 下多一個實作 {{nameof(ILangPack)}} 的類，再在 {{nameof(All)}} 多一個實例。

*默認語言不在這裡*：默認語言是執行期的選擇（見 `KeysAppCfg.Lang`），
本專案只提供譯文，不替應用決定啟動時顯示哪一種。

*本專案不隨主程式發佈*：主程式只看得到導出的 JSON，看不到這幾個類。
""")]
public partial class LangPacks {

	[Doc($$"""
	全部語言包。順序即加入 {{nameof(I18nSet)}} 的順序。

	*為何不排序*：閱讀順序由這裡決定，與語言代碼的字典序無關。
	""")]
	public IList<ILangPack> All { get; } = [
		new ZhHant(),
		new En(),
	];

	[Doc($$"""
	全部語言代碼，由 {{nameof(All)}} 推導。

	*用途*：與主程式 `AppI18n.Langes` 比對，兩份清單不一致就讓生成失敗。
	""")]
	public IList<str> Codes {
		get {
			return All.Select(x => x.LangInfo.Code).ToList();
		}
	}

	[Doc($$"""
	按語言代碼找語言包。
	#Prm[{{nameof(Code)}}][BCP47 語言標籤，例如 `zh-Hant`。]
	#Rtn[對應的語言包；沒有時回 null。]
	""")]
	public ILangPack? Find(str Code) {
		return All.FirstOrDefault(x => x.LangInfo.Code == Code);
	}

	[Doc($$"""
	把一個語言包攤成「鍵 → 模板」。

	*為何要這一步*：{{nameof(Tsinswreng.CsI18n)}} 只認「鍵 → 模板」，
	條目是應用側的宣告形狀，交出去之前要自己攤平。
	重複鍵會在 `Dictionary.Add` 這一步拋，不必另外檢查。
	#Prm[{{nameof(Pack)}}][語言包實例。]
	#Rtn[字典鍵 → 模板。]
	""")]
	public IDictionary<str, str> MapOf(ILangPack Pack) {
		var R = new Dictionary<str, str>();
		foreach (var Entry in Pack.MsgEntrys) {
			R.Add(Entry.KeyStr, Entry.Text);
		}
		return R;
	}

	[Doc($$"""
	把 {{nameof(All)}} 裝成一個 {{nameof(I18nSet)}}，供覆蓋率自檢與導出。

	*不設默認語言*：{{nameof(I18nSet)}} 只在空的時候把第一個加入的語言當默認，
	本專案不依賴這一點，默認語言由執行期配置決定。
	#Rtn[含全部語言的集合。]
	""")]
	public I18nSet MkSet() {
		var R = new I18nSet();
		foreach (var Pack in All) {
			R.AddLang(Pack.LangInfo.Code, MapOf(Pack));
		}
		return R;
	}
}
