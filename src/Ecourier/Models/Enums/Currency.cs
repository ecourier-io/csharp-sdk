namespace Ecourier;

/// <summary>The currency of a document, as its three-letter code.</summary>
public readonly record struct Currency
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public Currency(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>United Arab Emirates dirham.</summary>
    public static Currency AED => new("AED");

    /// <summary>Afghan afghani.</summary>
    public static Currency AFN => new("AFN");

    /// <summary>Albanian lek.</summary>
    public static Currency ALL => new("ALL");

    /// <summary>Armenian dram.</summary>
    public static Currency AMD => new("AMD");

    /// <summary>Angolan kwanza.</summary>
    public static Currency AOA => new("AOA");

    /// <summary>Argentine peso.</summary>
    public static Currency ARS => new("ARS");

    /// <summary>Australian dollar.</summary>
    public static Currency AUD => new("AUD");

    /// <summary>Aruban florin.</summary>
    public static Currency AWG => new("AWG");

    /// <summary>Azerbaijani manat.</summary>
    public static Currency AZN => new("AZN");

    /// <summary>Bosnia and Herzegovina convertible mark.</summary>
    public static Currency BAM => new("BAM");

    /// <summary>Barbados dollar.</summary>
    public static Currency BBD => new("BBD");

    /// <summary>Bangladeshi taka.</summary>
    public static Currency BDT => new("BDT");

    /// <summary>Bahraini dinar.</summary>
    public static Currency BHD => new("BHD");

    /// <summary>Burundian franc.</summary>
    public static Currency BIF => new("BIF");

    /// <summary>Bermudian dollar.</summary>
    public static Currency BMD => new("BMD");

    /// <summary>Brunei dollar.</summary>
    public static Currency BND => new("BND");

    /// <summary>Boliviano.</summary>
    public static Currency BOB => new("BOB");

    /// <summary>Brazilian real.</summary>
    public static Currency BRL => new("BRL");

    /// <summary>Bahamian dollar.</summary>
    public static Currency BSD => new("BSD");

    /// <summary>Bhutanese ngultrum.</summary>
    public static Currency BTN => new("BTN");

    /// <summary>Botswana pula.</summary>
    public static Currency BWP => new("BWP");

    /// <summary>Belarusian ruble.</summary>
    public static Currency BYN => new("BYN");

    /// <summary>Belize dollar.</summary>
    public static Currency BZD => new("BZD");

    /// <summary>Canadian dollar.</summary>
    public static Currency CAD => new("CAD");

    /// <summary>Congolese franc.</summary>
    public static Currency CDF => new("CDF");

    /// <summary>Swiss franc.</summary>
    public static Currency CHF => new("CHF");

    /// <summary>Chilean peso.</summary>
    public static Currency CLP => new("CLP");

    /// <summary>Chinese renminbi (yuan).</summary>
    public static Currency CNY => new("CNY");

    /// <summary>Colombian peso.</summary>
    public static Currency COP => new("COP");

    /// <summary>Costa Rican colon.</summary>
    public static Currency CRC => new("CRC");

    /// <summary>Cuban peso.</summary>
    public static Currency CUP => new("CUP");

    /// <summary>Cape Verdean escudo.</summary>
    public static Currency CVE => new("CVE");

    /// <summary>Czech koruna.</summary>
    public static Currency CZK => new("CZK");

    /// <summary>Djiboutian franc.</summary>
    public static Currency DJF => new("DJF");

    /// <summary>Danish krone.</summary>
    public static Currency DKK => new("DKK");

    /// <summary>Dominican peso.</summary>
    public static Currency DOP => new("DOP");

    /// <summary>Algerian dinar.</summary>
    public static Currency DZD => new("DZD");

    /// <summary>Egyptian pound.</summary>
    public static Currency EGP => new("EGP");

    /// <summary>Eritrean nakfa.</summary>
    public static Currency ERN => new("ERN");

    /// <summary>Ethiopian birr.</summary>
    public static Currency ETB => new("ETB");

    /// <summary>Euro.</summary>
    public static Currency EUR => new("EUR");

    /// <summary>Fiji dollar.</summary>
    public static Currency FJD => new("FJD");

    /// <summary>Falkland Islands pound.</summary>
    public static Currency FKP => new("FKP");

    /// <summary>Pound sterling.</summary>
    public static Currency GBP => new("GBP");

    /// <summary>Georgian lari.</summary>
    public static Currency GEL => new("GEL");

    /// <summary>Ghanaian cedi.</summary>
    public static Currency GHS => new("GHS");

    /// <summary>Gibraltar pound.</summary>
    public static Currency GIP => new("GIP");

    /// <summary>Gambian dalasi.</summary>
    public static Currency GMD => new("GMD");

    /// <summary>Guinean franc.</summary>
    public static Currency GNF => new("GNF");

    /// <summary>Guatemalan quetzal.</summary>
    public static Currency GTQ => new("GTQ");

    /// <summary>Guyanese dollar.</summary>
    public static Currency GYD => new("GYD");

    /// <summary>Hong Kong dollar.</summary>
    public static Currency HKD => new("HKD");

    /// <summary>Honduran lempira.</summary>
    public static Currency HNL => new("HNL");

    /// <summary>Haitian gourde.</summary>
    public static Currency HTG => new("HTG");

    /// <summary>Hungarian forint.</summary>
    public static Currency HUF => new("HUF");

    /// <summary>Indonesian rupiah.</summary>
    public static Currency IDR => new("IDR");

    /// <summary>Israeli new shekel.</summary>
    public static Currency ILS => new("ILS");

    /// <summary>Indian rupee.</summary>
    public static Currency INR => new("INR");

    /// <summary>Iraqi dinar.</summary>
    public static Currency IQD => new("IQD");

    /// <summary>Iranian rial.</summary>
    public static Currency IRR => new("IRR");

    /// <summary>Icelandic krona.</summary>
    public static Currency ISK => new("ISK");

    /// <summary>Jamaican dollar.</summary>
    public static Currency JMD => new("JMD");

    /// <summary>Jordanian dinar.</summary>
    public static Currency JOD => new("JOD");

    /// <summary>Japanese yen.</summary>
    public static Currency JPY => new("JPY");

    /// <summary>Kenyan shilling.</summary>
    public static Currency KES => new("KES");

    /// <summary>Kyrgyzstani som.</summary>
    public static Currency KGS => new("KGS");

    /// <summary>Cambodian riel.</summary>
    public static Currency KHR => new("KHR");

    /// <summary>Comoro franc.</summary>
    public static Currency KMF => new("KMF");

    /// <summary>North Korean won.</summary>
    public static Currency KPW => new("KPW");

    /// <summary>South Korean won.</summary>
    public static Currency KRW => new("KRW");

    /// <summary>Kuwaiti dinar.</summary>
    public static Currency KWD => new("KWD");

    /// <summary>Cayman Islands dollar.</summary>
    public static Currency KYD => new("KYD");

    /// <summary>Kazakhstani tenge.</summary>
    public static Currency KZT => new("KZT");

    /// <summary>Lao kip.</summary>
    public static Currency LAK => new("LAK");

    /// <summary>Lebanese pound.</summary>
    public static Currency LBP => new("LBP");

    /// <summary>Sri Lankan rupee.</summary>
    public static Currency LKR => new("LKR");

    /// <summary>Liberian dollar.</summary>
    public static Currency LRD => new("LRD");

    /// <summary>Lesotho loti.</summary>
    public static Currency LSL => new("LSL");

    /// <summary>Libyan dinar.</summary>
    public static Currency LYD => new("LYD");

    /// <summary>Moroccan dirham.</summary>
    public static Currency MAD => new("MAD");

    /// <summary>Moldovan leu.</summary>
    public static Currency MDL => new("MDL");

    /// <summary>Malagasy ariary.</summary>
    public static Currency MGA => new("MGA");

    /// <summary>Macedonian denar.</summary>
    public static Currency MKD => new("MKD");

    /// <summary>Myanmar kyat.</summary>
    public static Currency MMK => new("MMK");

    /// <summary>Mongolian tugrik.</summary>
    public static Currency MNT => new("MNT");

    /// <summary>Macanese pataca.</summary>
    public static Currency MOP => new("MOP");

    /// <summary>Mauritanian ouguiya.</summary>
    public static Currency MRU => new("MRU");

    /// <summary>Mauritian rupee.</summary>
    public static Currency MUR => new("MUR");

    /// <summary>Maldivian rufiyaa.</summary>
    public static Currency MVR => new("MVR");

    /// <summary>Malawian kwacha.</summary>
    public static Currency MWK => new("MWK");

    /// <summary>Mexican peso.</summary>
    public static Currency MXN => new("MXN");

    /// <summary>Malaysian ringgit.</summary>
    public static Currency MYR => new("MYR");

    /// <summary>Mozambican metical.</summary>
    public static Currency MZN => new("MZN");

    /// <summary>Namibian dollar.</summary>
    public static Currency NAD => new("NAD");

    /// <summary>Nigerian naira.</summary>
    public static Currency NGN => new("NGN");

    /// <summary>Nicaraguan cordoba.</summary>
    public static Currency NIO => new("NIO");

    /// <summary>Norwegian krone.</summary>
    public static Currency NOK => new("NOK");

    /// <summary>Nepalese rupee.</summary>
    public static Currency NPR => new("NPR");

    /// <summary>New Zealand dollar.</summary>
    public static Currency NZD => new("NZD");

    /// <summary>Omani rial.</summary>
    public static Currency OMR => new("OMR");

    /// <summary>Panamanian balboa.</summary>
    public static Currency PAB => new("PAB");

    /// <summary>Peruvian sol.</summary>
    public static Currency PEN => new("PEN");

    /// <summary>Papua New Guinean kina.</summary>
    public static Currency PGK => new("PGK");

    /// <summary>Philippine peso.</summary>
    public static Currency PHP => new("PHP");

    /// <summary>Pakistani rupee.</summary>
    public static Currency PKR => new("PKR");

    /// <summary>Polish zloty.</summary>
    public static Currency PLN => new("PLN");

    /// <summary>Paraguayan guarani.</summary>
    public static Currency PYG => new("PYG");

    /// <summary>Qatari riyal.</summary>
    public static Currency QAR => new("QAR");

    /// <summary>Romanian leu.</summary>
    public static Currency RON => new("RON");

    /// <summary>Serbian dinar.</summary>
    public static Currency RSD => new("RSD");

    /// <summary>Russian ruble.</summary>
    public static Currency RUB => new("RUB");

    /// <summary>Rwandan franc.</summary>
    public static Currency RWF => new("RWF");

    /// <summary>Saudi riyal.</summary>
    public static Currency SAR => new("SAR");

    /// <summary>Solomon Islands dollar.</summary>
    public static Currency SBD => new("SBD");

    /// <summary>Seychelles rupee.</summary>
    public static Currency SCR => new("SCR");

    /// <summary>Sudanese pound.</summary>
    public static Currency SDG => new("SDG");

    /// <summary>Swedish krona.</summary>
    public static Currency SEK => new("SEK");

    /// <summary>Singapore dollar.</summary>
    public static Currency SGD => new("SGD");

    /// <summary>Saint Helena pound.</summary>
    public static Currency SHP => new("SHP");

    /// <summary>Sierra Leonean leone.</summary>
    public static Currency SLE => new("SLE");

    /// <summary>Somali shilling.</summary>
    public static Currency SOS => new("SOS");

    /// <summary>Surinamese dollar.</summary>
    public static Currency SRD => new("SRD");

    /// <summary>South Sudanese pound.</summary>
    public static Currency SSP => new("SSP");

    /// <summary>Sao Tome and Principe dobra.</summary>
    public static Currency STN => new("STN");

    /// <summary>Salvadoran colon.</summary>
    public static Currency SVC => new("SVC");

    /// <summary>Syrian pound.</summary>
    public static Currency SYP => new("SYP");

    /// <summary>Swazi lilangeni (Eswatini).</summary>
    public static Currency SZL => new("SZL");

    /// <summary>Thai baht.</summary>
    public static Currency THB => new("THB");

    /// <summary>Tajikistani somoni.</summary>
    public static Currency TJS => new("TJS");

    /// <summary>Turkmenistan manat.</summary>
    public static Currency TMT => new("TMT");

    /// <summary>Tunisian dinar.</summary>
    public static Currency TND => new("TND");

    /// <summary>Tongan pa'anga.</summary>
    public static Currency TOP => new("TOP");

    /// <summary>Turkish lira.</summary>
    public static Currency TRY => new("TRY");

    /// <summary>Trinidad and Tobago dollar.</summary>
    public static Currency TTD => new("TTD");

    /// <summary>New Taiwan dollar.</summary>
    public static Currency TWD => new("TWD");

    /// <summary>Tanzanian shilling.</summary>
    public static Currency TZS => new("TZS");

    /// <summary>Ukrainian hryvnia.</summary>
    public static Currency UAH => new("UAH");

    /// <summary>Ugandan shilling.</summary>
    public static Currency UGX => new("UGX");

    /// <summary>United States dollar.</summary>
    public static Currency USD => new("USD");

    /// <summary>Uruguayan peso.</summary>
    public static Currency UYU => new("UYU");

    /// <summary>Uzbekistani sum.</summary>
    public static Currency UZS => new("UZS");

    /// <summary>Venezuelan digital bolivar.</summary>
    public static Currency VED => new("VED");

    /// <summary>Venezuelan sovereign bolivar.</summary>
    public static Currency VES => new("VES");

    /// <summary>Vietnamese dong.</summary>
    public static Currency VND => new("VND");

    /// <summary>Vanuatu vatu.</summary>
    public static Currency VUV => new("VUV");

    /// <summary>Samoan tala.</summary>
    public static Currency WST => new("WST");

    /// <summary>CFA franc BEAC (Central Africa).</summary>
    public static Currency XAF => new("XAF");

    /// <summary>East Caribbean dollar.</summary>
    public static Currency XCD => new("XCD");

    /// <summary>Caribbean guilder (Curacao and Sint Maarten).</summary>
    public static Currency XCG => new("XCG");

    /// <summary>CFA franc BCEAO (West Africa).</summary>
    public static Currency XOF => new("XOF");

    /// <summary>CFP franc (French Pacific territories).</summary>
    public static Currency XPF => new("XPF");

    /// <summary>Yemeni rial.</summary>
    public static Currency YER => new("YER");

    /// <summary>South African rand.</summary>
    public static Currency ZAR => new("ZAR");

    /// <summary>Zambian kwacha.</summary>
    public static Currency ZMW => new("ZMW");

    /// <summary>Zimbabwe Gold.</summary>
    public static Currency ZWG => new("ZWG");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

