namespace TswgCsTpl.Common.Entity;
using Tsinswreng.CsSql;
using TswgCsTpl.Infra.Json;
using Tsinswreng.CsEntity.CsSql;
using Tsinswreng.CsEntity;

public interface IAppPoBase : IBasePoBase,IAppSerializable {

}

[Doc($$"""
{nameof(IPoBase)} 的默認實現。實體繼承它即可獲得三個共同列。
#Eg[
	```cs
	public partial class PoUser : PoBase, I_Id<IdUser> {
		public IdUser Id { get; set; } = new();
	}
	```
]
""")]
public class AppPoBase:BasePoBase,IAppPoBase{
	
}

[Doc("建表相關的共用配置：主鍵列名、三共同列的映射、軟刪列的 SQL 片段。")]
public static class PoBaseTblCfg {
	[Doc($$"""
	配置 {nameof(IPoBase)} 的三個共同列，並把軟刪語義接到 CsSql 上。

	*為何軟刪要在這裡接*：CsSql 的 `WhereNonDel()`／`SqlIsNonDel()` 全靠表上的
	`SoftDelCol`；不配它的話查詢會把已刪的行一起返回，這是最容易漏、也最難察覺的錯。
	#Prm[{{nameof(Setter)}}][目標表的配置器。]
	#Rtn[同一個配置器，便於串接。]
	""")]
	public static ITblSetter<T> CfgAppPoBase<T>(ITblSetter<T> Setter)
		where T : IBasePoBase, new()
	{
		return TblCfg.CfgPoBase(Setter);
	}
}
