//Impl: 聲明見 AppCfg.cs。
namespace TswgCsTpl.Infra.Cfg;

using Tsinswreng.CsCfg;
using Tsinswreng.CsCfg.Json;

public partial class AppCfg{

	public partial void Setup(I_GetBaseDir BaseDir){
		// 門面的名字: 事件負載與日誌裡用它標識「這一層」
		Name = "app";

		// 1: 只讀那份。檔案不存在就當空源; 流不長期開著, 每次要用才開(見 CfgFile 的說明)。
		RoCfgPath = MkCfgPath(BaseDir, RoCfgFileName);
		RoCfg = new JsonCfgReader(null, "file");
		RoCfg.FnReload = ()=> CfgFile.Read(RoCfgPath, RoCfg.DocOpts, RoCfg.MkDict);
		RoCfg.FnReloadAsy = (Ct)=> CfgFile.ReadAsy(RoCfgPath, RoCfg.DocOpts, RoCfg.MkDict, Ct);
		// 建構子沒有流時不會載入, 這裡補一次; 直接賦 Dict 而不是呼叫 Reload, 免得 Setup 期間就拋事件
		RoCfg.Dict = CfgFile.Read(RoCfgPath, RoCfg.DocOpts, RoCfg.MkDict);

		// 2: 可寫那份。位置可以由只讀配置的 RwCfgPath 鍵改寫,
		//    所以必須先讀過只讀配置才決定——這是兩份檔案之間唯一的耦合。
		var RwRel = RoCfg.Get(KeysAppCfg.RwCfgPath);
		if(str.IsNullOrWhiteSpace(RwRel)){
			RwRel = DfltRwCfgFileName;
		}
		RwCfgPath = MkCfgPath(BaseDir, RwRel);
		RwCfg = new JsonCfgAccessor(null, null, "gui");
		RwCfg.FnReload = ()=> CfgFile.Read(RwCfgPath, RwCfg.DocOpts, RwCfg.MkDict);
		RwCfg.FnReloadAsy = (Ct)=> CfgFile.ReadAsy(RwCfgPath, RwCfg.DocOpts, RwCfg.MkDict, Ct);
		RwCfg.FnSave = (Dict)=> CfgFile.Write(RwCfgPath, Dict, RwCfg.WriterOpts);
		RwCfg.FnSaveAsy = (Dict)=> CfgFile.WriteAsy(RwCfgPath, Dict, RwCfg.WriterOpts, default);
		// 已有的 GUI 配置要先讀進來, 否則第一次 Save 會把它整份蓋掉
		RwCfg.Dict = CfgFile.Read(RwCfgPath, RwCfg.DocOpts, RwCfg.MkDict);

		// 3: 疊起來。順序即優先級: 只讀那份在前, GUI 那份在後。
		//    SetSrcs 會負責訂閱各源的事件, 之後變更信號就從這一層轉發出去。
		SetSrcs([RoCfg, RwCfg]);
		// Writable 必須是 Srcs 的一員, 所以只能放在 SetSrcs 之後; 順序反了 setter 會拋
		Writable = RwCfg;
	}

	/// 拼出配置檔的絕對路徑。
	/// 走一次 GetFullPath 是為了把分隔符正規化: 配置裡寫 `sub/Gui.jsonc` 與 `sub\Gui.jsonc`
	/// 應該得到同一個字符串, 否則日誌裡會出現兩種寫法、比對路徑時也容易失敗。
	private static str MkCfgPath(I_GetBaseDir BaseDir, str Rel){
		return Path.GetFullPath(BaseDir.Combine(Rel));
	}
}
