namespace TswgCsTpl.Common.Entity;
using Tsinswreng.CsSql;
using TswgCsTpl.Infra.Json;
using Tsinswreng.CsEntity.CsSql;
using Tsinswreng.CsEntity;

public interface IAppPoBase : IBasePoBase,IAppSerializable {

}

public class AppPoBase:BasePoBase,IAppPoBase{
	
}


public static class PoBaseTblCfg {
	public static ITblSetter<T> CfgAppPoBase<T>(ITblSetter<T> Setter)
		where T : IBasePoBase, new()
	{
		return TblCfg.CfgPoBase(Setter);
	}
}
