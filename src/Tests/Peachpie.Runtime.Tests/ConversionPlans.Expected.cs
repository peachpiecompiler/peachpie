namespace Peachpie.Runtime.Tests
{
    partial class ConversionTablesTest
    {
        /// <summary>
        /// Expected output of <see cref="PlansForWellKnownTypes"/>: mode, source type, target type, plan.
        /// Reviewed by hand; regenerate from the test's failure message when a conversion method is added on purpose.
        /// </summary>
        const string ExpectedPlans = @"Cast bool -> bool: Identity
Cast bool -> long: NumericIL
Cast bool -> int: Sequence(NumericIL, NumericIL)
Cast bool -> double: NumericIL
Cast bool -> string: Conversions.CastToString(Boolean)
Cast bool -> PhpString: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CastToPhpString(PhpValue, Context))
Cast bool -> PhpNumber: Sequence(PhpValue.op_Implicit(Boolean), PhpValue.op_Explicit(PhpValue))
Cast bool -> PhpValue: PhpValue.op_Implicit(Boolean)
Cast bool -> PhpAlias: None
Cast bool -> PhpArray: PhpArray.op_Explicit(Boolean)
Cast bool -> object: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CastToObject(PhpValue))
Cast bool -> stdClass: None
Cast bool -> PhpResource: None
Cast long -> bool: Conversions.CastToBoolean(Int64)
Cast long -> long: Identity
Cast long -> int: NumericIL
Cast long -> double: NumericIL
Cast long -> string: Conversions.CastToString(Int64)
Cast long -> PhpString: Sequence(PhpValue.op_Implicit(Int64), Conversions.CastToPhpString(PhpValue, Context))
Cast long -> PhpNumber: PhpNumber.op_Implicit(Int64)
Cast long -> PhpValue: PhpValue.op_Implicit(Int64)
Cast long -> PhpAlias: None
Cast long -> PhpArray: PhpArray.op_Explicit(Int64)
Cast long -> object: Sequence(PhpValue.op_Implicit(Int64), Conversions.CastToObject(PhpValue))
Cast long -> stdClass: None
Cast long -> PhpResource: None
Cast int -> bool: Sequence(NumericIL, Conversions.CastToBoolean(Int64))
Cast int -> long: NumericIL
Cast int -> int: Identity
Cast int -> double: Sequence(NumericIL, NumericIL)
Cast int -> string: Sequence(NumericIL, Conversions.CastToString(Int64))
Cast int -> PhpString: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CastToPhpString(PhpValue, Context)))
Cast int -> PhpNumber: Sequence(NumericIL, PhpNumber.op_Implicit(Int64))
Cast int -> PhpValue: Sequence(NumericIL, PhpValue.op_Implicit(Int64))
Cast int -> PhpAlias: None
Cast int -> PhpArray: Sequence(NumericIL, PhpArray.op_Explicit(Int64))
Cast int -> object: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CastToObject(PhpValue)))
Cast int -> stdClass: None
Cast int -> PhpResource: None
Cast double -> bool: Conversions.CastToBoolean(Double)
Cast double -> long: Conversions.CastToLong(Double)
Cast double -> int: Sequence(Conversions.CastToLong(Double), NumericIL)
Cast double -> double: Identity
Cast double -> string: Conversions.CastToString(Double)
Cast double -> PhpString: Sequence(PhpValue.op_Implicit(Double), Conversions.CastToPhpString(PhpValue, Context))
Cast double -> PhpNumber: PhpNumber.op_Implicit(Double)
Cast double -> PhpValue: PhpValue.op_Implicit(Double)
Cast double -> PhpAlias: None
Cast double -> PhpArray: PhpArray.op_Explicit(Double)
Cast double -> object: Sequence(PhpValue.op_Implicit(Double), Conversions.CastToObject(PhpValue))
Cast double -> stdClass: None
Cast double -> PhpResource: None
Cast string -> bool: Conversions.CastToBoolean(String)
Cast string -> long: Conversions.CastToLong(String)
Cast string -> int: Sequence(Conversions.CastToLong(String), NumericIL)
Cast string -> double: Conversions.CastToDouble(String)
Cast string -> string: Identity
Cast string -> PhpString: PhpString.op_Implicit(String)
Cast string -> PhpNumber: Sequence(PhpValue.op_Implicit(String), PhpValue.op_Explicit(PhpValue))
Cast string -> PhpValue: PhpValue.op_Implicit(String)
Cast string -> PhpAlias: None
Cast string -> PhpArray: PhpArray.op_Explicit(String)
Cast string -> object: Sequence(PhpValue.op_Implicit(String), Conversions.CastToObject(PhpValue))
Cast string -> stdClass: None
Cast string -> PhpResource: None
Cast PhpString -> bool: PhpString.op_Explicit(PhpString)
Cast PhpString -> long: PhpString.op_Explicit(PhpString)
Cast PhpString -> int: Sequence(PhpString.op_Explicit(PhpString), NumericIL)
Cast PhpString -> double: PhpString.op_Explicit(PhpString)
Cast PhpString -> string: Conversions.CastToString(PhpString, Context)
Cast PhpString -> PhpString: Identity
Cast PhpString -> PhpNumber: Sequence(PhpString.op_Implicit(PhpString), PhpValue.op_Explicit(PhpValue))
Cast PhpString -> PhpValue: PhpString.op_Implicit(PhpString)
Cast PhpString -> PhpAlias: None
Cast PhpString -> PhpArray: PhpArray.op_Explicit(PhpString)
Cast PhpString -> object: Sequence(PhpString.op_Implicit(PhpString), Conversions.CastToObject(PhpValue))
Cast PhpString -> stdClass: None
Cast PhpString -> PhpResource: None
Cast PhpNumber -> bool: PhpNumber.op_Implicit(PhpNumber)
Cast PhpNumber -> long: PhpNumber.op_Implicit(PhpNumber)
Cast PhpNumber -> int: Sequence(PhpNumber.op_Implicit(PhpNumber), NumericIL)
Cast PhpNumber -> double: PhpNumber.op_Implicit(PhpNumber)
Cast PhpNumber -> string: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CastToString(PhpValue, Context))
Cast PhpNumber -> PhpString: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CastToPhpString(PhpValue, Context))
Cast PhpNumber -> PhpNumber: Identity
Cast PhpNumber -> PhpValue: PhpValue.op_Implicit(PhpNumber)
Cast PhpNumber -> PhpAlias: None
Cast PhpNumber -> PhpArray: Sequence(PhpValue.op_Implicit(PhpNumber), PhpValue.op_Explicit(PhpValue))
Cast PhpNumber -> object: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CastToObject(PhpValue))
Cast PhpNumber -> stdClass: None
Cast PhpNumber -> PhpResource: None
Cast PhpValue -> bool: PhpValue.op_Explicit(PhpValue)
Cast PhpValue -> long: PhpValue.op_Explicit(PhpValue)
Cast PhpValue -> int: Sequence(PhpValue.op_Explicit(PhpValue), NumericIL)
Cast PhpValue -> double: PhpValue.op_Explicit(PhpValue)
Cast PhpValue -> string: Conversions.CastToString(PhpValue, Context)
Cast PhpValue -> PhpString: Conversions.CastToPhpString(PhpValue, Context)
Cast PhpValue -> PhpNumber: PhpValue.op_Explicit(PhpValue)
Cast PhpValue -> PhpValue: Identity
Cast PhpValue -> PhpAlias: None
Cast PhpValue -> PhpArray: PhpValue.op_Explicit(PhpValue)
Cast PhpValue -> object: Conversions.CastToObject(PhpValue)
Cast PhpValue -> stdClass: None
Cast PhpValue -> PhpResource: None
Cast PhpAlias -> bool: PhpAlias.op_Explicit(PhpAlias)
Cast PhpAlias -> long: PhpAlias.op_Explicit(PhpAlias)
Cast PhpAlias -> int: Sequence(PhpAlias.op_Explicit(PhpAlias), NumericIL)
Cast PhpAlias -> double: PhpAlias.op_Explicit(PhpAlias)
Cast PhpAlias -> string: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CastToString(PhpValue, Context))
Cast PhpAlias -> PhpString: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CastToPhpString(PhpValue, Context))
Cast PhpAlias -> PhpNumber: Sequence(PhpAlias.op_Implicit(PhpAlias), PhpValue.op_Explicit(PhpValue))
Cast PhpAlias -> PhpValue: PhpAlias.op_Implicit(PhpAlias)
Cast PhpAlias -> PhpAlias: Identity
Cast PhpAlias -> PhpArray: PhpAlias.op_Explicit(PhpAlias)
Cast PhpAlias -> object: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CastToObject(PhpValue))
Cast PhpAlias -> stdClass: None
Cast PhpAlias -> PhpResource: None
Cast PhpArray -> bool: PhpArray.op_Explicit(PhpArray)
Cast PhpArray -> long: Sequence(PhpValue.op_Implicit(PhpArray), PhpValue.op_Explicit(PhpValue))
Cast PhpArray -> int: Sequence(Sequence(PhpValue.op_Implicit(PhpArray), PhpValue.op_Explicit(PhpValue)), NumericIL)
Cast PhpArray -> double: PhpArray.op_Explicit(PhpArray)
Cast PhpArray -> string: PhpArray.op_Explicit(PhpArray)
Cast PhpArray -> PhpString: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CastToPhpString(PhpValue, Context))
Cast PhpArray -> PhpNumber: Sequence(PhpValue.op_Implicit(PhpArray), PhpValue.op_Explicit(PhpValue))
Cast PhpArray -> PhpValue: PhpValue.op_Implicit(PhpArray)
Cast PhpArray -> PhpAlias: None
Cast PhpArray -> PhpArray: Identity
Cast PhpArray -> object: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CastToObject(PhpValue))
Cast PhpArray -> stdClass: None
Cast PhpArray -> PhpResource: None
Cast object -> bool: Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue))
Cast object -> long: Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue))
Cast object -> int: Sequence(Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue)), NumericIL)
Cast object -> double: Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue))
Cast object -> string: Conversions.CastToString(Object)
Cast object -> PhpString: Sequence(Conversions.CastToPhpValue(Object), Conversions.CastToPhpString(PhpValue, Context))
Cast object -> PhpNumber: Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue))
Cast object -> PhpValue: Conversions.CastToPhpValue(Object)
Cast object -> PhpAlias: None
Cast object -> PhpArray: Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue))
Cast object -> object: Identity
Cast object -> stdClass: None
Cast object -> PhpResource: None
Cast stdClass -> bool: Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue))
Cast stdClass -> long: Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue))
Cast stdClass -> int: Sequence(Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue)), NumericIL)
Cast stdClass -> double: Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue))
Cast stdClass -> string: Conversions.CastToString(Object)
Cast stdClass -> PhpString: Sequence(Conversions.CastToPhpValue(Object), Conversions.CastToPhpString(PhpValue, Context))
Cast stdClass -> PhpNumber: Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue))
Cast stdClass -> PhpValue: Conversions.CastToPhpValue(Object)
Cast stdClass -> PhpAlias: None
Cast stdClass -> PhpArray: Sequence(Conversions.CastToPhpValue(Object), PhpValue.op_Explicit(PhpValue))
Cast stdClass -> object: ReferenceCast
Cast stdClass -> stdClass: Identity
Cast stdClass -> PhpResource: None
Cast PhpResource -> bool: Sequence(PhpResource.op_Implicit(PhpResource), PhpValue.op_Explicit(PhpValue))
Cast PhpResource -> long: Sequence(PhpResource.op_Implicit(PhpResource), PhpValue.op_Explicit(PhpValue))
Cast PhpResource -> int: Sequence(Sequence(PhpResource.op_Implicit(PhpResource), PhpValue.op_Explicit(PhpValue)), NumericIL)
Cast PhpResource -> double: Sequence(PhpResource.op_Implicit(PhpResource), PhpValue.op_Explicit(PhpValue))
Cast PhpResource -> string: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CastToString(PhpValue, Context))
Cast PhpResource -> PhpString: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CastToPhpString(PhpValue, Context))
Cast PhpResource -> PhpNumber: Sequence(PhpResource.op_Implicit(PhpResource), PhpValue.op_Explicit(PhpValue))
Cast PhpResource -> PhpValue: PhpResource.op_Implicit(PhpResource)
Cast PhpResource -> PhpAlias: None
Cast PhpResource -> PhpArray: Sequence(PhpResource.op_Implicit(PhpResource), PhpValue.op_Explicit(PhpValue))
Cast PhpResource -> object: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CastToObject(PhpValue))
Cast PhpResource -> stdClass: None
Cast PhpResource -> PhpResource: Identity
Coerce bool -> bool: Identity
Coerce bool -> long: NumericIL
Coerce bool -> int: Sequence(NumericIL, NumericIL)
Coerce bool -> double: NumericIL
Coerce bool -> string: Conversions.CoerceToString(Boolean)
Coerce bool -> PhpString: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceToPhpString(PhpValue, Context))
Coerce bool -> PhpNumber: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceToPhpNumber(PhpValue))
Coerce bool -> PhpValue: PhpValue.op_Implicit(Boolean)
Coerce bool -> PhpAlias: None
Coerce bool -> PhpArray: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceToPhpArray(PhpValue))
Coerce bool -> object: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceToObject(PhpValue))
Coerce bool -> stdClass: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceToClass<stdClass>(PhpValue))
Coerce bool -> PhpResource: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceToResource(PhpValue))
Coerce long -> bool: Conversions.CoerceToBoolean(Int64)
Coerce long -> long: Identity
Coerce long -> int: NumericIL
Coerce long -> double: NumericIL
Coerce long -> string: Conversions.CoerceToString(Int64)
Coerce long -> PhpString: Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToPhpString(PhpValue, Context))
Coerce long -> PhpNumber: PhpNumber.op_Implicit(Int64)
Coerce long -> PhpValue: PhpValue.op_Implicit(Int64)
Coerce long -> PhpAlias: None
Coerce long -> PhpArray: Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToPhpArray(PhpValue))
Coerce long -> object: Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToObject(PhpValue))
Coerce long -> stdClass: Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToClass<stdClass>(PhpValue))
Coerce long -> PhpResource: Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToResource(PhpValue))
Coerce int -> bool: Sequence(NumericIL, Conversions.CoerceToBoolean(Int64))
Coerce int -> long: NumericIL
Coerce int -> int: Identity
Coerce int -> double: Sequence(NumericIL, NumericIL)
Coerce int -> string: Sequence(NumericIL, Conversions.CoerceToString(Int64))
Coerce int -> PhpString: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToPhpString(PhpValue, Context)))
Coerce int -> PhpNumber: Sequence(NumericIL, PhpNumber.op_Implicit(Int64))
Coerce int -> PhpValue: Sequence(NumericIL, PhpValue.op_Implicit(Int64))
Coerce int -> PhpAlias: None
Coerce int -> PhpArray: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToPhpArray(PhpValue)))
Coerce int -> object: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToObject(PhpValue)))
Coerce int -> stdClass: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToClass<stdClass>(PhpValue)))
Coerce int -> PhpResource: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToResource(PhpValue)))
Coerce double -> bool: Conversions.CoerceToBoolean(Double)
Coerce double -> long: Conversions.CoerceToLong(Double, Context)
Coerce double -> int: Sequence(Conversions.CoerceToLong(Double, Context), NumericIL)
Coerce double -> double: Identity
Coerce double -> string: Conversions.CoerceToString(Double)
Coerce double -> PhpString: Sequence(PhpValue.op_Implicit(Double), Conversions.CoerceToPhpString(PhpValue, Context))
Coerce double -> PhpNumber: PhpNumber.op_Implicit(Double)
Coerce double -> PhpValue: PhpValue.op_Implicit(Double)
Coerce double -> PhpAlias: None
Coerce double -> PhpArray: Sequence(PhpValue.op_Implicit(Double), Conversions.CoerceToPhpArray(PhpValue))
Coerce double -> object: Sequence(PhpValue.op_Implicit(Double), Conversions.CoerceToObject(PhpValue))
Coerce double -> stdClass: Sequence(PhpValue.op_Implicit(Double), Conversions.CoerceToClass<stdClass>(PhpValue))
Coerce double -> PhpResource: Sequence(PhpValue.op_Implicit(Double), Conversions.CoerceToResource(PhpValue))
Coerce string -> bool: Conversions.CoerceToBoolean(String)
Coerce string -> long: Conversions.CoerceToLong(String, Context)
Coerce string -> int: Sequence(Conversions.CoerceToLong(String, Context), NumericIL)
Coerce string -> double: Conversions.CoerceToDouble(String)
Coerce string -> string: Identity
Coerce string -> PhpString: PhpString.op_Implicit(String)
Coerce string -> PhpNumber: Sequence(PhpValue.op_Implicit(String), Conversions.CoerceToPhpNumber(PhpValue))
Coerce string -> PhpValue: PhpValue.op_Implicit(String)
Coerce string -> PhpAlias: None
Coerce string -> PhpArray: Sequence(PhpValue.op_Implicit(String), Conversions.CoerceToPhpArray(PhpValue))
Coerce string -> object: Sequence(PhpValue.op_Implicit(String), Conversions.CoerceToObject(PhpValue))
Coerce string -> stdClass: Sequence(PhpValue.op_Implicit(String), Conversions.CoerceToClass<stdClass>(PhpValue))
Coerce string -> PhpResource: Sequence(PhpValue.op_Implicit(String), Conversions.CoerceToResource(PhpValue))
Coerce PhpString -> bool: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToBoolean(PhpValue))
Coerce PhpString -> long: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToLong(PhpValue, Context))
Coerce PhpString -> int: Sequence(Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToLong(PhpValue, Context)), NumericIL)
Coerce PhpString -> double: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToDouble(PhpValue))
Coerce PhpString -> string: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToString(PhpValue, Context))
Coerce PhpString -> PhpString: Identity
Coerce PhpString -> PhpNumber: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToPhpNumber(PhpValue))
Coerce PhpString -> PhpValue: PhpString.op_Implicit(PhpString)
Coerce PhpString -> PhpAlias: None
Coerce PhpString -> PhpArray: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToPhpArray(PhpValue))
Coerce PhpString -> object: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToObject(PhpValue))
Coerce PhpString -> stdClass: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToClass<stdClass>(PhpValue))
Coerce PhpString -> PhpResource: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToResource(PhpValue))
Coerce PhpNumber -> bool: PhpNumber.op_Implicit(PhpNumber)
Coerce PhpNumber -> long: Conversions.CoerceToLong(PhpNumber, Context)
Coerce PhpNumber -> int: Sequence(Conversions.CoerceToLong(PhpNumber, Context), NumericIL)
Coerce PhpNumber -> double: PhpNumber.op_Implicit(PhpNumber)
Coerce PhpNumber -> string: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceToString(PhpValue, Context))
Coerce PhpNumber -> PhpString: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceToPhpString(PhpValue, Context))
Coerce PhpNumber -> PhpNumber: Identity
Coerce PhpNumber -> PhpValue: PhpValue.op_Implicit(PhpNumber)
Coerce PhpNumber -> PhpAlias: None
Coerce PhpNumber -> PhpArray: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceToPhpArray(PhpValue))
Coerce PhpNumber -> object: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceToObject(PhpValue))
Coerce PhpNumber -> stdClass: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceToClass<stdClass>(PhpValue))
Coerce PhpNumber -> PhpResource: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceToResource(PhpValue))
Coerce PhpValue -> bool: Conversions.CoerceToBoolean(PhpValue)
Coerce PhpValue -> long: Conversions.CoerceToLong(PhpValue, Context)
Coerce PhpValue -> int: Sequence(Conversions.CoerceToLong(PhpValue, Context), NumericIL)
Coerce PhpValue -> double: Conversions.CoerceToDouble(PhpValue)
Coerce PhpValue -> string: Conversions.CoerceToString(PhpValue, Context)
Coerce PhpValue -> PhpString: Conversions.CoerceToPhpString(PhpValue, Context)
Coerce PhpValue -> PhpNumber: Conversions.CoerceToPhpNumber(PhpValue)
Coerce PhpValue -> PhpValue: Identity
Coerce PhpValue -> PhpAlias: None
Coerce PhpValue -> PhpArray: Conversions.CoerceToPhpArray(PhpValue)
Coerce PhpValue -> object: Conversions.CoerceToObject(PhpValue)
Coerce PhpValue -> stdClass: Conversions.CoerceToClass<stdClass>(PhpValue)
Coerce PhpValue -> PhpResource: Conversions.CoerceToResource(PhpValue)
Coerce PhpAlias -> bool: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToBoolean(PhpValue))
Coerce PhpAlias -> long: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToLong(PhpValue, Context))
Coerce PhpAlias -> int: Sequence(Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToLong(PhpValue, Context)), NumericIL)
Coerce PhpAlias -> double: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToDouble(PhpValue))
Coerce PhpAlias -> string: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToString(PhpValue, Context))
Coerce PhpAlias -> PhpString: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToPhpString(PhpValue, Context))
Coerce PhpAlias -> PhpNumber: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToPhpNumber(PhpValue))
Coerce PhpAlias -> PhpValue: PhpAlias.op_Implicit(PhpAlias)
Coerce PhpAlias -> PhpAlias: Identity
Coerce PhpAlias -> PhpArray: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToPhpArray(PhpValue))
Coerce PhpAlias -> object: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToObject(PhpValue))
Coerce PhpAlias -> stdClass: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToClass<stdClass>(PhpValue))
Coerce PhpAlias -> PhpResource: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToResource(PhpValue))
Coerce PhpArray -> bool: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToBoolean(PhpValue))
Coerce PhpArray -> long: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToLong(PhpValue, Context))
Coerce PhpArray -> int: Sequence(Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToLong(PhpValue, Context)), NumericIL)
Coerce PhpArray -> double: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToDouble(PhpValue))
Coerce PhpArray -> string: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToString(PhpValue, Context))
Coerce PhpArray -> PhpString: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToPhpString(PhpValue, Context))
Coerce PhpArray -> PhpNumber: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToPhpNumber(PhpValue))
Coerce PhpArray -> PhpValue: PhpValue.op_Implicit(PhpArray)
Coerce PhpArray -> PhpAlias: None
Coerce PhpArray -> PhpArray: Identity
Coerce PhpArray -> object: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToObject(PhpValue))
Coerce PhpArray -> stdClass: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToClass<stdClass>(PhpValue))
Coerce PhpArray -> PhpResource: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToResource(PhpValue))
Coerce object -> bool: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToBoolean(PhpValue))
Coerce object -> long: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToLong(PhpValue, Context))
Coerce object -> int: Sequence(Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToLong(PhpValue, Context)), NumericIL)
Coerce object -> double: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToDouble(PhpValue))
Coerce object -> string: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToString(PhpValue, Context))
Coerce object -> PhpString: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToPhpString(PhpValue, Context))
Coerce object -> PhpNumber: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToPhpNumber(PhpValue))
Coerce object -> PhpValue: None
Coerce object -> PhpAlias: None
Coerce object -> PhpArray: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToPhpArray(PhpValue))
Coerce object -> object: Identity
Coerce object -> stdClass: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToClass<stdClass>(PhpValue))
Coerce object -> PhpResource: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToResource(PhpValue))
Coerce stdClass -> bool: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToBoolean(PhpValue))
Coerce stdClass -> long: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToLong(PhpValue, Context))
Coerce stdClass -> int: Sequence(Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToLong(PhpValue, Context)), NumericIL)
Coerce stdClass -> double: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToDouble(PhpValue))
Coerce stdClass -> string: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToString(PhpValue, Context))
Coerce stdClass -> PhpString: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToPhpString(PhpValue, Context))
Coerce stdClass -> PhpNumber: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToPhpNumber(PhpValue))
Coerce stdClass -> PhpValue: None
Coerce stdClass -> PhpAlias: None
Coerce stdClass -> PhpArray: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToPhpArray(PhpValue))
Coerce stdClass -> object: ReferenceCast
Coerce stdClass -> stdClass: Identity
Coerce stdClass -> PhpResource: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToResource(PhpValue))
Coerce PhpResource -> bool: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToBoolean(PhpValue))
Coerce PhpResource -> long: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToLong(PhpValue, Context))
Coerce PhpResource -> int: Sequence(Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToLong(PhpValue, Context)), NumericIL)
Coerce PhpResource -> double: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToDouble(PhpValue))
Coerce PhpResource -> string: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToString(PhpValue, Context))
Coerce PhpResource -> PhpString: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToPhpString(PhpValue, Context))
Coerce PhpResource -> PhpNumber: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToPhpNumber(PhpValue))
Coerce PhpResource -> PhpValue: PhpResource.op_Implicit(PhpResource)
Coerce PhpResource -> PhpAlias: None
Coerce PhpResource -> PhpArray: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToPhpArray(PhpValue))
Coerce PhpResource -> object: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToObject(PhpValue))
Coerce PhpResource -> stdClass: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToClass<stdClass>(PhpValue))
Coerce PhpResource -> PhpResource: Identity
CoerceInternal bool -> bool: Identity
CoerceInternal bool -> long: NumericIL
CoerceInternal bool -> int: Sequence(NumericIL, NumericIL)
CoerceInternal bool -> double: NumericIL
CoerceInternal bool -> string: Conversions.CoerceToString(Boolean)
CoerceInternal bool -> PhpString: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceInternalToPhpString(PhpValue, Context))
CoerceInternal bool -> PhpNumber: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceInternalToPhpNumber(PhpValue))
CoerceInternal bool -> PhpValue: PhpValue.op_Implicit(Boolean)
CoerceInternal bool -> PhpAlias: None
CoerceInternal bool -> PhpArray: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceToPhpArray(PhpValue))
CoerceInternal bool -> object: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceToObject(PhpValue))
CoerceInternal bool -> stdClass: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceToClass<stdClass>(PhpValue))
CoerceInternal bool -> PhpResource: Sequence(PhpValue.op_Implicit(Boolean), Conversions.CoerceToResource(PhpValue))
CoerceInternal long -> bool: Conversions.CoerceToBoolean(Int64)
CoerceInternal long -> long: Identity
CoerceInternal long -> int: NumericIL
CoerceInternal long -> double: NumericIL
CoerceInternal long -> string: Conversions.CoerceToString(Int64)
CoerceInternal long -> PhpString: Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceInternalToPhpString(PhpValue, Context))
CoerceInternal long -> PhpNumber: PhpNumber.op_Implicit(Int64)
CoerceInternal long -> PhpValue: PhpValue.op_Implicit(Int64)
CoerceInternal long -> PhpAlias: None
CoerceInternal long -> PhpArray: Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToPhpArray(PhpValue))
CoerceInternal long -> object: Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToObject(PhpValue))
CoerceInternal long -> stdClass: Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToClass<stdClass>(PhpValue))
CoerceInternal long -> PhpResource: Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToResource(PhpValue))
CoerceInternal int -> bool: Sequence(NumericIL, Conversions.CoerceToBoolean(Int64))
CoerceInternal int -> long: NumericIL
CoerceInternal int -> int: Identity
CoerceInternal int -> double: Sequence(NumericIL, NumericIL)
CoerceInternal int -> string: Sequence(NumericIL, Conversions.CoerceToString(Int64))
CoerceInternal int -> PhpString: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceInternalToPhpString(PhpValue, Context)))
CoerceInternal int -> PhpNumber: Sequence(NumericIL, PhpNumber.op_Implicit(Int64))
CoerceInternal int -> PhpValue: Sequence(NumericIL, PhpValue.op_Implicit(Int64))
CoerceInternal int -> PhpAlias: None
CoerceInternal int -> PhpArray: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToPhpArray(PhpValue)))
CoerceInternal int -> object: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToObject(PhpValue)))
CoerceInternal int -> stdClass: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToClass<stdClass>(PhpValue)))
CoerceInternal int -> PhpResource: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.CoerceToResource(PhpValue)))
CoerceInternal double -> bool: Conversions.CoerceToBoolean(Double)
CoerceInternal double -> long: Conversions.CoerceToLong(Double, Context)
CoerceInternal double -> int: Sequence(Conversions.CoerceToLong(Double, Context), NumericIL)
CoerceInternal double -> double: Identity
CoerceInternal double -> string: Conversions.CoerceToString(Double)
CoerceInternal double -> PhpString: Sequence(PhpValue.op_Implicit(Double), Conversions.CoerceInternalToPhpString(PhpValue, Context))
CoerceInternal double -> PhpNumber: PhpNumber.op_Implicit(Double)
CoerceInternal double -> PhpValue: PhpValue.op_Implicit(Double)
CoerceInternal double -> PhpAlias: None
CoerceInternal double -> PhpArray: Sequence(PhpValue.op_Implicit(Double), Conversions.CoerceToPhpArray(PhpValue))
CoerceInternal double -> object: Sequence(PhpValue.op_Implicit(Double), Conversions.CoerceToObject(PhpValue))
CoerceInternal double -> stdClass: Sequence(PhpValue.op_Implicit(Double), Conversions.CoerceToClass<stdClass>(PhpValue))
CoerceInternal double -> PhpResource: Sequence(PhpValue.op_Implicit(Double), Conversions.CoerceToResource(PhpValue))
CoerceInternal string -> bool: Conversions.CoerceToBoolean(String)
CoerceInternal string -> long: Conversions.CoerceToLong(String, Context)
CoerceInternal string -> int: Sequence(Conversions.CoerceToLong(String, Context), NumericIL)
CoerceInternal string -> double: Conversions.CoerceToDouble(String)
CoerceInternal string -> string: Identity
CoerceInternal string -> PhpString: PhpString.op_Implicit(String)
CoerceInternal string -> PhpNumber: Sequence(PhpValue.op_Implicit(String), Conversions.CoerceInternalToPhpNumber(PhpValue))
CoerceInternal string -> PhpValue: PhpValue.op_Implicit(String)
CoerceInternal string -> PhpAlias: None
CoerceInternal string -> PhpArray: Sequence(PhpValue.op_Implicit(String), Conversions.CoerceToPhpArray(PhpValue))
CoerceInternal string -> object: Sequence(PhpValue.op_Implicit(String), Conversions.CoerceToObject(PhpValue))
CoerceInternal string -> stdClass: Sequence(PhpValue.op_Implicit(String), Conversions.CoerceToClass<stdClass>(PhpValue))
CoerceInternal string -> PhpResource: Sequence(PhpValue.op_Implicit(String), Conversions.CoerceToResource(PhpValue))
CoerceInternal PhpString -> bool: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceInternalToBoolean(PhpValue))
CoerceInternal PhpString -> long: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceInternalToLong(PhpValue, Context))
CoerceInternal PhpString -> int: Sequence(Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceInternalToLong(PhpValue, Context)), NumericIL)
CoerceInternal PhpString -> double: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceInternalToDouble(PhpValue))
CoerceInternal PhpString -> string: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceInternalToString(PhpValue, Context))
CoerceInternal PhpString -> PhpString: Identity
CoerceInternal PhpString -> PhpNumber: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceInternalToPhpNumber(PhpValue))
CoerceInternal PhpString -> PhpValue: PhpString.op_Implicit(PhpString)
CoerceInternal PhpString -> PhpAlias: None
CoerceInternal PhpString -> PhpArray: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToPhpArray(PhpValue))
CoerceInternal PhpString -> object: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToObject(PhpValue))
CoerceInternal PhpString -> stdClass: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToClass<stdClass>(PhpValue))
CoerceInternal PhpString -> PhpResource: Sequence(PhpString.op_Implicit(PhpString), Conversions.CoerceToResource(PhpValue))
CoerceInternal PhpNumber -> bool: PhpNumber.op_Implicit(PhpNumber)
CoerceInternal PhpNumber -> long: Conversions.CoerceToLong(PhpNumber, Context)
CoerceInternal PhpNumber -> int: Sequence(Conversions.CoerceToLong(PhpNumber, Context), NumericIL)
CoerceInternal PhpNumber -> double: PhpNumber.op_Implicit(PhpNumber)
CoerceInternal PhpNumber -> string: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceInternalToString(PhpValue, Context))
CoerceInternal PhpNumber -> PhpString: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceInternalToPhpString(PhpValue, Context))
CoerceInternal PhpNumber -> PhpNumber: Identity
CoerceInternal PhpNumber -> PhpValue: PhpValue.op_Implicit(PhpNumber)
CoerceInternal PhpNumber -> PhpAlias: None
CoerceInternal PhpNumber -> PhpArray: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceToPhpArray(PhpValue))
CoerceInternal PhpNumber -> object: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceToObject(PhpValue))
CoerceInternal PhpNumber -> stdClass: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceToClass<stdClass>(PhpValue))
CoerceInternal PhpNumber -> PhpResource: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.CoerceToResource(PhpValue))
CoerceInternal PhpValue -> bool: Conversions.CoerceInternalToBoolean(PhpValue)
CoerceInternal PhpValue -> long: Conversions.CoerceInternalToLong(PhpValue, Context)
CoerceInternal PhpValue -> int: Sequence(Conversions.CoerceInternalToLong(PhpValue, Context), NumericIL)
CoerceInternal PhpValue -> double: Conversions.CoerceInternalToDouble(PhpValue)
CoerceInternal PhpValue -> string: Conversions.CoerceInternalToString(PhpValue, Context)
CoerceInternal PhpValue -> PhpString: Conversions.CoerceInternalToPhpString(PhpValue, Context)
CoerceInternal PhpValue -> PhpNumber: Conversions.CoerceInternalToPhpNumber(PhpValue)
CoerceInternal PhpValue -> PhpValue: Identity
CoerceInternal PhpValue -> PhpAlias: None
CoerceInternal PhpValue -> PhpArray: Conversions.CoerceToPhpArray(PhpValue)
CoerceInternal PhpValue -> object: Conversions.CoerceToObject(PhpValue)
CoerceInternal PhpValue -> stdClass: Conversions.CoerceToClass<stdClass>(PhpValue)
CoerceInternal PhpValue -> PhpResource: Conversions.CoerceToResource(PhpValue)
CoerceInternal PhpAlias -> bool: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceInternalToBoolean(PhpValue))
CoerceInternal PhpAlias -> long: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceInternalToLong(PhpValue, Context))
CoerceInternal PhpAlias -> int: Sequence(Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceInternalToLong(PhpValue, Context)), NumericIL)
CoerceInternal PhpAlias -> double: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceInternalToDouble(PhpValue))
CoerceInternal PhpAlias -> string: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceInternalToString(PhpValue, Context))
CoerceInternal PhpAlias -> PhpString: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceInternalToPhpString(PhpValue, Context))
CoerceInternal PhpAlias -> PhpNumber: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceInternalToPhpNumber(PhpValue))
CoerceInternal PhpAlias -> PhpValue: PhpAlias.op_Implicit(PhpAlias)
CoerceInternal PhpAlias -> PhpAlias: Identity
CoerceInternal PhpAlias -> PhpArray: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToPhpArray(PhpValue))
CoerceInternal PhpAlias -> object: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToObject(PhpValue))
CoerceInternal PhpAlias -> stdClass: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToClass<stdClass>(PhpValue))
CoerceInternal PhpAlias -> PhpResource: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.CoerceToResource(PhpValue))
CoerceInternal PhpArray -> bool: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceInternalToBoolean(PhpValue))
CoerceInternal PhpArray -> long: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceInternalToLong(PhpValue, Context))
CoerceInternal PhpArray -> int: Sequence(Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceInternalToLong(PhpValue, Context)), NumericIL)
CoerceInternal PhpArray -> double: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceInternalToDouble(PhpValue))
CoerceInternal PhpArray -> string: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceInternalToString(PhpValue, Context))
CoerceInternal PhpArray -> PhpString: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceInternalToPhpString(PhpValue, Context))
CoerceInternal PhpArray -> PhpNumber: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceInternalToPhpNumber(PhpValue))
CoerceInternal PhpArray -> PhpValue: PhpValue.op_Implicit(PhpArray)
CoerceInternal PhpArray -> PhpAlias: None
CoerceInternal PhpArray -> PhpArray: Identity
CoerceInternal PhpArray -> object: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToObject(PhpValue))
CoerceInternal PhpArray -> stdClass: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToClass<stdClass>(PhpValue))
CoerceInternal PhpArray -> PhpResource: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.CoerceToResource(PhpValue))
CoerceInternal object -> bool: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToBoolean(PhpValue))
CoerceInternal object -> long: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToLong(PhpValue, Context))
CoerceInternal object -> int: Sequence(Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToLong(PhpValue, Context)), NumericIL)
CoerceInternal object -> double: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToDouble(PhpValue))
CoerceInternal object -> string: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToString(PhpValue, Context))
CoerceInternal object -> PhpString: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToPhpString(PhpValue, Context))
CoerceInternal object -> PhpNumber: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToPhpNumber(PhpValue))
CoerceInternal object -> PhpValue: None
CoerceInternal object -> PhpAlias: None
CoerceInternal object -> PhpArray: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToPhpArray(PhpValue))
CoerceInternal object -> object: Identity
CoerceInternal object -> stdClass: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToClass<stdClass>(PhpValue))
CoerceInternal object -> PhpResource: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToResource(PhpValue))
CoerceInternal stdClass -> bool: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToBoolean(PhpValue))
CoerceInternal stdClass -> long: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToLong(PhpValue, Context))
CoerceInternal stdClass -> int: Sequence(Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToLong(PhpValue, Context)), NumericIL)
CoerceInternal stdClass -> double: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToDouble(PhpValue))
CoerceInternal stdClass -> string: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToString(PhpValue, Context))
CoerceInternal stdClass -> PhpString: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToPhpString(PhpValue, Context))
CoerceInternal stdClass -> PhpNumber: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceInternalToPhpNumber(PhpValue))
CoerceInternal stdClass -> PhpValue: None
CoerceInternal stdClass -> PhpAlias: None
CoerceInternal stdClass -> PhpArray: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToPhpArray(PhpValue))
CoerceInternal stdClass -> object: ReferenceCast
CoerceInternal stdClass -> stdClass: Identity
CoerceInternal stdClass -> PhpResource: Sequence(Conversions.CastToPhpValue(Object), Conversions.CoerceToResource(PhpValue))
CoerceInternal PhpResource -> bool: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceInternalToBoolean(PhpValue))
CoerceInternal PhpResource -> long: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceInternalToLong(PhpValue, Context))
CoerceInternal PhpResource -> int: Sequence(Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceInternalToLong(PhpValue, Context)), NumericIL)
CoerceInternal PhpResource -> double: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceInternalToDouble(PhpValue))
CoerceInternal PhpResource -> string: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceInternalToString(PhpValue, Context))
CoerceInternal PhpResource -> PhpString: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceInternalToPhpString(PhpValue, Context))
CoerceInternal PhpResource -> PhpNumber: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceInternalToPhpNumber(PhpValue))
CoerceInternal PhpResource -> PhpValue: PhpResource.op_Implicit(PhpResource)
CoerceInternal PhpResource -> PhpAlias: None
CoerceInternal PhpResource -> PhpArray: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToPhpArray(PhpValue))
CoerceInternal PhpResource -> object: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToObject(PhpValue))
CoerceInternal PhpResource -> stdClass: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.CoerceToClass<stdClass>(PhpValue))
CoerceInternal PhpResource -> PhpResource: Identity
Strict bool -> bool: Identity
Strict bool -> long: Sequence(PhpValue.op_Implicit(Boolean), Conversions.StrictToLong(PhpValue))
Strict bool -> int: Sequence(Sequence(PhpValue.op_Implicit(Boolean), Conversions.StrictToLong(PhpValue)), NumericIL)
Strict bool -> double: Sequence(PhpValue.op_Implicit(Boolean), Conversions.StrictToDouble(PhpValue))
Strict bool -> string: Sequence(PhpValue.op_Implicit(Boolean), Conversions.StrictToString(PhpValue, Context))
Strict bool -> PhpString: Sequence(PhpValue.op_Implicit(Boolean), Conversions.StrictToPhpString(PhpValue, Context))
Strict bool -> PhpNumber: Sequence(PhpValue.op_Implicit(Boolean), Conversions.StrictToPhpNumber(PhpValue))
Strict bool -> PhpValue: PhpValue.op_Implicit(Boolean)
Strict bool -> PhpAlias: None
Strict bool -> PhpArray: Sequence(PhpValue.op_Implicit(Boolean), Conversions.StrictToPhpArray(PhpValue))
Strict bool -> object: Sequence(PhpValue.op_Implicit(Boolean), Conversions.StrictToObject(PhpValue))
Strict bool -> stdClass: Sequence(PhpValue.op_Implicit(Boolean), Conversions.StrictToClass<stdClass>(PhpValue))
Strict bool -> PhpResource: Sequence(PhpValue.op_Implicit(Boolean), Conversions.StrictToResource(PhpValue))
Strict long -> bool: Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToBoolean(PhpValue))
Strict long -> long: Identity
Strict long -> int: NumericIL
Strict long -> double: NumericIL
Strict long -> string: Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToString(PhpValue, Context))
Strict long -> PhpString: Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToPhpString(PhpValue, Context))
Strict long -> PhpNumber: PhpNumber.op_Implicit(Int64)
Strict long -> PhpValue: PhpValue.op_Implicit(Int64)
Strict long -> PhpAlias: None
Strict long -> PhpArray: Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToPhpArray(PhpValue))
Strict long -> object: Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToObject(PhpValue))
Strict long -> stdClass: Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToClass<stdClass>(PhpValue))
Strict long -> PhpResource: Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToResource(PhpValue))
Strict int -> bool: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToBoolean(PhpValue)))
Strict int -> long: NumericIL
Strict int -> int: Identity
Strict int -> double: Sequence(NumericIL, NumericIL)
Strict int -> string: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToString(PhpValue, Context)))
Strict int -> PhpString: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToPhpString(PhpValue, Context)))
Strict int -> PhpNumber: Sequence(NumericIL, PhpNumber.op_Implicit(Int64))
Strict int -> PhpValue: Sequence(NumericIL, PhpValue.op_Implicit(Int64))
Strict int -> PhpAlias: None
Strict int -> PhpArray: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToPhpArray(PhpValue)))
Strict int -> object: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToObject(PhpValue)))
Strict int -> stdClass: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToClass<stdClass>(PhpValue)))
Strict int -> PhpResource: Sequence(NumericIL, Sequence(PhpValue.op_Implicit(Int64), Conversions.StrictToResource(PhpValue)))
Strict double -> bool: Sequence(PhpValue.op_Implicit(Double), Conversions.StrictToBoolean(PhpValue))
Strict double -> long: Sequence(PhpValue.op_Implicit(Double), Conversions.StrictToLong(PhpValue))
Strict double -> int: Sequence(Sequence(PhpValue.op_Implicit(Double), Conversions.StrictToLong(PhpValue)), NumericIL)
Strict double -> double: Identity
Strict double -> string: Sequence(PhpValue.op_Implicit(Double), Conversions.StrictToString(PhpValue, Context))
Strict double -> PhpString: Sequence(PhpValue.op_Implicit(Double), Conversions.StrictToPhpString(PhpValue, Context))
Strict double -> PhpNumber: PhpNumber.op_Implicit(Double)
Strict double -> PhpValue: PhpValue.op_Implicit(Double)
Strict double -> PhpAlias: None
Strict double -> PhpArray: Sequence(PhpValue.op_Implicit(Double), Conversions.StrictToPhpArray(PhpValue))
Strict double -> object: Sequence(PhpValue.op_Implicit(Double), Conversions.StrictToObject(PhpValue))
Strict double -> stdClass: Sequence(PhpValue.op_Implicit(Double), Conversions.StrictToClass<stdClass>(PhpValue))
Strict double -> PhpResource: Sequence(PhpValue.op_Implicit(Double), Conversions.StrictToResource(PhpValue))
Strict string -> bool: Sequence(PhpValue.op_Implicit(String), Conversions.StrictToBoolean(PhpValue))
Strict string -> long: Sequence(PhpValue.op_Implicit(String), Conversions.StrictToLong(PhpValue))
Strict string -> int: Sequence(Sequence(PhpValue.op_Implicit(String), Conversions.StrictToLong(PhpValue)), NumericIL)
Strict string -> double: Sequence(PhpValue.op_Implicit(String), Conversions.StrictToDouble(PhpValue))
Strict string -> string: Identity
Strict string -> PhpString: PhpString.op_Implicit(String)
Strict string -> PhpNumber: Sequence(PhpValue.op_Implicit(String), Conversions.StrictToPhpNumber(PhpValue))
Strict string -> PhpValue: PhpValue.op_Implicit(String)
Strict string -> PhpAlias: None
Strict string -> PhpArray: Sequence(PhpValue.op_Implicit(String), Conversions.StrictToPhpArray(PhpValue))
Strict string -> object: Sequence(PhpValue.op_Implicit(String), Conversions.StrictToObject(PhpValue))
Strict string -> stdClass: Sequence(PhpValue.op_Implicit(String), Conversions.StrictToClass<stdClass>(PhpValue))
Strict string -> PhpResource: Sequence(PhpValue.op_Implicit(String), Conversions.StrictToResource(PhpValue))
Strict PhpString -> bool: Sequence(PhpString.op_Implicit(PhpString), Conversions.StrictToBoolean(PhpValue))
Strict PhpString -> long: Sequence(PhpString.op_Implicit(PhpString), Conversions.StrictToLong(PhpValue))
Strict PhpString -> int: Sequence(Sequence(PhpString.op_Implicit(PhpString), Conversions.StrictToLong(PhpValue)), NumericIL)
Strict PhpString -> double: Sequence(PhpString.op_Implicit(PhpString), Conversions.StrictToDouble(PhpValue))
Strict PhpString -> string: Sequence(PhpString.op_Implicit(PhpString), Conversions.StrictToString(PhpValue, Context))
Strict PhpString -> PhpString: Identity
Strict PhpString -> PhpNumber: Sequence(PhpString.op_Implicit(PhpString), Conversions.StrictToPhpNumber(PhpValue))
Strict PhpString -> PhpValue: PhpString.op_Implicit(PhpString)
Strict PhpString -> PhpAlias: None
Strict PhpString -> PhpArray: Sequence(PhpString.op_Implicit(PhpString), Conversions.StrictToPhpArray(PhpValue))
Strict PhpString -> object: Sequence(PhpString.op_Implicit(PhpString), Conversions.StrictToObject(PhpValue))
Strict PhpString -> stdClass: Sequence(PhpString.op_Implicit(PhpString), Conversions.StrictToClass<stdClass>(PhpValue))
Strict PhpString -> PhpResource: Sequence(PhpString.op_Implicit(PhpString), Conversions.StrictToResource(PhpValue))
Strict PhpNumber -> bool: PhpNumber.op_Implicit(PhpNumber)
Strict PhpNumber -> long: PhpNumber.op_Implicit(PhpNumber)
Strict PhpNumber -> int: Sequence(PhpNumber.op_Implicit(PhpNumber), NumericIL)
Strict PhpNumber -> double: PhpNumber.op_Implicit(PhpNumber)
Strict PhpNumber -> string: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.StrictToString(PhpValue, Context))
Strict PhpNumber -> PhpString: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.StrictToPhpString(PhpValue, Context))
Strict PhpNumber -> PhpNumber: Identity
Strict PhpNumber -> PhpValue: PhpValue.op_Implicit(PhpNumber)
Strict PhpNumber -> PhpAlias: None
Strict PhpNumber -> PhpArray: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.StrictToPhpArray(PhpValue))
Strict PhpNumber -> object: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.StrictToObject(PhpValue))
Strict PhpNumber -> stdClass: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.StrictToClass<stdClass>(PhpValue))
Strict PhpNumber -> PhpResource: Sequence(PhpValue.op_Implicit(PhpNumber), Conversions.StrictToResource(PhpValue))
Strict PhpValue -> bool: Conversions.StrictToBoolean(PhpValue)
Strict PhpValue -> long: Conversions.StrictToLong(PhpValue)
Strict PhpValue -> int: Sequence(Conversions.StrictToLong(PhpValue), NumericIL)
Strict PhpValue -> double: Conversions.StrictToDouble(PhpValue)
Strict PhpValue -> string: Conversions.StrictToString(PhpValue, Context)
Strict PhpValue -> PhpString: Conversions.StrictToPhpString(PhpValue, Context)
Strict PhpValue -> PhpNumber: Conversions.StrictToPhpNumber(PhpValue)
Strict PhpValue -> PhpValue: Identity
Strict PhpValue -> PhpAlias: None
Strict PhpValue -> PhpArray: Conversions.StrictToPhpArray(PhpValue)
Strict PhpValue -> object: Conversions.StrictToObject(PhpValue)
Strict PhpValue -> stdClass: Conversions.StrictToClass<stdClass>(PhpValue)
Strict PhpValue -> PhpResource: Conversions.StrictToResource(PhpValue)
Strict PhpAlias -> bool: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.StrictToBoolean(PhpValue))
Strict PhpAlias -> long: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.StrictToLong(PhpValue))
Strict PhpAlias -> int: Sequence(Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.StrictToLong(PhpValue)), NumericIL)
Strict PhpAlias -> double: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.StrictToDouble(PhpValue))
Strict PhpAlias -> string: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.StrictToString(PhpValue, Context))
Strict PhpAlias -> PhpString: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.StrictToPhpString(PhpValue, Context))
Strict PhpAlias -> PhpNumber: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.StrictToPhpNumber(PhpValue))
Strict PhpAlias -> PhpValue: PhpAlias.op_Implicit(PhpAlias)
Strict PhpAlias -> PhpAlias: Identity
Strict PhpAlias -> PhpArray: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.StrictToPhpArray(PhpValue))
Strict PhpAlias -> object: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.StrictToObject(PhpValue))
Strict PhpAlias -> stdClass: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.StrictToClass<stdClass>(PhpValue))
Strict PhpAlias -> PhpResource: Sequence(PhpAlias.op_Implicit(PhpAlias), Conversions.StrictToResource(PhpValue))
Strict PhpArray -> bool: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.StrictToBoolean(PhpValue))
Strict PhpArray -> long: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.StrictToLong(PhpValue))
Strict PhpArray -> int: Sequence(Sequence(PhpValue.op_Implicit(PhpArray), Conversions.StrictToLong(PhpValue)), NumericIL)
Strict PhpArray -> double: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.StrictToDouble(PhpValue))
Strict PhpArray -> string: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.StrictToString(PhpValue, Context))
Strict PhpArray -> PhpString: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.StrictToPhpString(PhpValue, Context))
Strict PhpArray -> PhpNumber: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.StrictToPhpNumber(PhpValue))
Strict PhpArray -> PhpValue: PhpValue.op_Implicit(PhpArray)
Strict PhpArray -> PhpAlias: None
Strict PhpArray -> PhpArray: Identity
Strict PhpArray -> object: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.StrictToObject(PhpValue))
Strict PhpArray -> stdClass: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.StrictToClass<stdClass>(PhpValue))
Strict PhpArray -> PhpResource: Sequence(PhpValue.op_Implicit(PhpArray), Conversions.StrictToResource(PhpValue))
Strict object -> bool: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToBoolean(PhpValue))
Strict object -> long: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToLong(PhpValue))
Strict object -> int: Sequence(Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToLong(PhpValue)), NumericIL)
Strict object -> double: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToDouble(PhpValue))
Strict object -> string: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToString(PhpValue, Context))
Strict object -> PhpString: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToPhpString(PhpValue, Context))
Strict object -> PhpNumber: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToPhpNumber(PhpValue))
Strict object -> PhpValue: None
Strict object -> PhpAlias: None
Strict object -> PhpArray: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToPhpArray(PhpValue))
Strict object -> object: Identity
Strict object -> stdClass: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToClass<stdClass>(PhpValue))
Strict object -> PhpResource: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToResource(PhpValue))
Strict stdClass -> bool: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToBoolean(PhpValue))
Strict stdClass -> long: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToLong(PhpValue))
Strict stdClass -> int: Sequence(Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToLong(PhpValue)), NumericIL)
Strict stdClass -> double: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToDouble(PhpValue))
Strict stdClass -> string: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToString(PhpValue, Context))
Strict stdClass -> PhpString: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToPhpString(PhpValue, Context))
Strict stdClass -> PhpNumber: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToPhpNumber(PhpValue))
Strict stdClass -> PhpValue: None
Strict stdClass -> PhpAlias: None
Strict stdClass -> PhpArray: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToPhpArray(PhpValue))
Strict stdClass -> object: ReferenceCast
Strict stdClass -> stdClass: Identity
Strict stdClass -> PhpResource: Sequence(Conversions.CastToPhpValue(Object), Conversions.StrictToResource(PhpValue))
Strict PhpResource -> bool: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.StrictToBoolean(PhpValue))
Strict PhpResource -> long: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.StrictToLong(PhpValue))
Strict PhpResource -> int: Sequence(Sequence(PhpResource.op_Implicit(PhpResource), Conversions.StrictToLong(PhpValue)), NumericIL)
Strict PhpResource -> double: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.StrictToDouble(PhpValue))
Strict PhpResource -> string: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.StrictToString(PhpValue, Context))
Strict PhpResource -> PhpString: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.StrictToPhpString(PhpValue, Context))
Strict PhpResource -> PhpNumber: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.StrictToPhpNumber(PhpValue))
Strict PhpResource -> PhpValue: PhpResource.op_Implicit(PhpResource)
Strict PhpResource -> PhpAlias: None
Strict PhpResource -> PhpArray: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.StrictToPhpArray(PhpValue))
Strict PhpResource -> object: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.StrictToObject(PhpValue))
Strict PhpResource -> stdClass: Sequence(PhpResource.op_Implicit(PhpResource), Conversions.StrictToClass<stdClass>(PhpValue))
Strict PhpResource -> PhpResource: Identity
";
    }
}
