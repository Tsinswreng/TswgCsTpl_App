//Impl: 聲明見 ServerCfg.cs。
namespace TswgCsTpl.Server.Infra.Cfg;

using Tsinswreng.CsCfg;
using Tsinswreng.CsCfg.Json;
using TswgCsTpl.Infra.Cfg;

public partial class ServerCfg{

	public partial void Setup(str BaseDir){
		// 門面的名字: 事件負載與日誌裡用它標識「這一層」
		Name = "server";
		CfgPath = Path.Combine(BaseDir, CfgFileName);

		// 檔案不存在就當空源: 服務端的默認值都寫在鍵上, 沒有配置檔也能起來。
		// 流不長期開著, 每次要用才開(見 CfgFile 的說明)。
		Cfg = new JsonCfgReader(null, "file");
		Cfg.FnReload = ()=> CfgFile.Read(CfgPath, Cfg.DocOpts, Cfg.MkDict);
		Cfg.FnReloadAsy = (Ct)=> CfgFile.ReadAsy(CfgPath, Cfg.DocOpts, Cfg.MkDict, Ct);
		// 建構子沒有流時不會載入, 這裡補一次; 直接賦 Dict 而不是呼叫 Reload, 免得 Setup 期間就拋事件
		Cfg.Dict = CfgFile.Read(CfgPath, Cfg.DocOpts, Cfg.MkDict);

		// 單源。沒有可寫源, 所以寫入與保存都是 no-op。
		SetSrcs([Cfg]);
	}

	public partial str PgConnStr(){
		// 逐項取值而不是拼一條寫死的字符串: 每一項都能被配置檔案單獨覆寫,
		// 缺失時各自退回鍵上宣告的默認值。
		return $"""
			Host={this.Get(KeysServerCfg.Pg.Host)}
			;Port={this.Get(KeysServerCfg.Pg.Port)}
			;Database={this.Get(KeysServerCfg.Pg.Database)}
			;Username={this.Get(KeysServerCfg.Pg.UserId)}
			;Password={this.Get(KeysServerCfg.Pg.Password)}
			""";
	}
}
