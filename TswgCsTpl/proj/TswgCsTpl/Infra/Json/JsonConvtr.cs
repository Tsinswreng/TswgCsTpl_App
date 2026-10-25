namespace TswgCsTpl.Infra.Json;

using System.Text.Json;
using System.Text.Json.Serialization;
using Tsinswreng.CsCore;

[Doc($$"""
強類型值類型的通用轉換器：把實作了 {{nameof(IRawValueSerializable)}} 的結構序列化成裸值。

*為何要有它*：強類型 Id 本質只包一個標量，若照預設序列化會變成 `{"Value":123}`；
而對外協議約定的是裸的 Low64Base 字串。{{nameof(IRawValueSerializable)}} 那兩個方法
就是「自身 ⇄ 裸值」的鉤子，本類只負責把它接到 STJ。

*為何不是 `JsonConverterFactory`*：泛型轉換器由源碼生成器按具體型別逐一 `new` 出來
（`new JsonConvtr<IdUser>()`）再掛進 options，執行期不需要反射 `MakeGenericType`，故 AOT 安全。

*為何放在應用這一側*：轉換器認的是「本應用有哪些值類型要扁平成裸值」，
屬應用約定；庫只提供 `{{nameof(IRawValueSerializable)}}` 這條抽象。

#Eg[
	```cs
	partial struct IdUser : IRawValueSerializable {
		object? I_ToSerialized.ToSerialized(object? Obj) {
			return Obj is IdUser Id ? Id.ToString() : Obj;
		}
		object? I_ToDeSerialized.ToDeSerialized(object? Obj) {
			return Obj is str S ? new IdUser(/* Low64Base 還原 */) : Obj;
		}
	}
	// 掛進 options 之後：序列化 new IdUser() 得到 "\"……\""（一個 JSON 字串），不是 {"Value":…}
	```
]
""")]
public class JsonConvtr<T> : JsonConverter<T>
	where T : struct, IRawValueSerializable
{
	[Doc($$"""
	把 JSON 裸值讀回 {{nameof(T)}}。

	*為何先 `ParseValue` 再分派*：裸值可能是字串（Low64Base）也可能是數字（時間戳之類），
	本類不知道 `{{nameof(T)}}` 的約定，只知道它要一個 `object?`，故把 JSON 的形狀照實轉成 CLR 標量再交給 `{{nameof(I_ToDeSerialized.ToDeSerialized)}}`。
	""")]
	public sealed override T Read(
		ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options
	) {
		using var Doc = JsonDocument.ParseValue(ref reader);
		var Ele = Doc.RootElement;
		// 1: 只認字串與數字兩種裸值；其餘（null/物件/陣列）交給 ToDeSerialized 自己決定怎麼處理。
		object? Raw = Ele.ValueKind switch {
			JsonValueKind.String => Ele.GetString(),
			JsonValueKind.Number when Ele.TryGetInt64(out var L) => L,
			JsonValueKind.Number => Ele.GetDouble(),
			_ => null,
		};
		// 2: 值類型沒有「未初始化實例」以外的方式叫介面預設實作，故先取 default 再呼叫。
		var Inst = default(T);
		return (T)Inst.ToDeSerialized(Raw)!;
	}

	[Doc($$"""
	把 {{nameof(T)}} 寫成裸值。

	*為何用 {{nameof(RawValueCtx)}} 而不是調用方的 options*：`ToSerialized` 交回的 `object?` 是 `str`／`i64`／`f64` 之一，
	這幾種型別的 metadata 已在 {{nameof(RawValueCtx)}} 裡靜態備好，直接拿來寫就不必做型別判斷，
	也不會因為調用方 options 沒登記這幾個型別而在 AOT 下失敗。
	""")]
	public sealed override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) {
		var Raw = value.ToSerialized(value);
		JsonSerializer.Serialize(writer, Raw, RawValueCtx.Default.Object);
	}
}

[Doc($$"""
{{nameof(JsonConvtr<>)}} 寫裸值時用的最小上下文。

*為何要獨立一個 context*：這裡只會序列化 `str`／`i64`／`f64`／`obj` 四種型別，
另立一份可避免污染業務的 context（也避免在 AOT 下要求業務 context 額外登記這幾個型別）。
*為何 `obj` 也要登記*：`{{nameof(IRawValueSerializable)}}` 的方法簽名是 `object?`，
呼叫點拿到的靜態型別就是 `object`，序列化時必須有它的 metadata。
""")]
[JsonSourceGenerationOptions(
	WriteIndented = false,
	PropertyNamingPolicy = JsonKnownNamingPolicy.Unspecified
)]
[JsonSerializable(typeof(str))]
[JsonSerializable(typeof(i64))]
[JsonSerializable(typeof(f64))]
[JsonSerializable(typeof(obj))]
internal partial class RawValueCtx : JsonSerializerContext{
}
