#pragma warning disable CA1707 // An underscore separates a scheme authority from its code.
namespace Ecourier;

/// <summary>Participant identifier scheme code (for example GLN, DK:CVR).</summary>
public readonly record struct IdentifierScheme
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public IdentifierScheme(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>Data Universal Numbering System (D-U-N-S Number) (ICD 0060). Identifier: 9 digits.</summary>
    public static IdentifierScheme DUNS => new("DUNS");

    /// <summary>Directorates of the European Commission (ICD 0130).</summary>
    public static IdentifierScheme EU_NAL => new("EU:NAL");

    /// <summary>Business Registers Network (ICD 9913).</summary>
    public static IdentifierScheme EU_REID => new("EU:REID");

    /// <summary>National ministries of Economy VAT number (ICD 9912).</summary>
    public static IdentifierScheme EU_VAT => new("EU:VAT");

    /// <summary>Global Location Number (ICD 0088). Identifier: 13 digits.</summary>
    public static IdentifierScheme GLN => new("GLN");

    /// <summary>GS1 identification keys (ICD 0209).</summary>
    public static IdentifierScheme GS1 => new("GS1");

    /// <summary>International Bank Account Number (ICD 9918).</summary>
    public static IdentifierScheme IBAN => new("IBAN");

    /// <summary>Legal Entity Identifier (ICD 0199). Identifier: 20 letters or digits.</summary>
    public static IdentifierScheme LEI => new("LEI");

    /// <summary>OpenPeppol Service Provider Identification Scheme (ICD 0242).</summary>
    public static IdentifierScheme SPIS => new("SPIS");

    /// <summary>UBL.BE Party Identifier (ICD 0193).</summary>
    public static IdentifierScheme UBLBE => new("UBLBE");

    /// <summary>Andorra VAT number (ICD 9922).</summary>
    public static IdentifierScheme AD_VAT => new("AD:VAT");

    /// <summary>UAE Tax Identification Number (ICD 0235).</summary>
    public static IdentifierScheme AE_TIN => new("AE:TIN");

    /// <summary>Albania VAT number (ICD 9923).</summary>
    public static IdentifierScheme AL_VAT => new("AL:VAT");

    /// <summary>Firmenidentifikationsnummer der Statistik Austria (ICD 9916).</summary>
    public static IdentifierScheme AT_CID => new("AT:CID");

    /// <summary>Austrian government number (ICD 9915).</summary>
    public static IdentifierScheme AT_GOV => new("AT:GOV");

    /// <summary>Kennziffer des Unternehmensregisters (ICD 9919).</summary>
    public static IdentifierScheme AT_KUR => new("AT:KUR");

    /// <summary>Austrian VAT number (ICD 9914). Identifier: 2 to 14 letters or digits.</summary>
    public static IdentifierScheme AT_VAT => new("AT:VAT");

    /// <summary>Australian Business Number (ICD 0151).</summary>
    public static IdentifierScheme AU_ABN => new("AU:ABN");

    /// <summary>Bosnia and Herzegovina VAT number (ICD 9924).</summary>
    public static IdentifierScheme BA_VAT => new("BA:VAT");

    /// <summary>Numero d'entreprise / ondernemingsnummer / Unternehmensnummer (ICD 0208).</summary>
    public static IdentifierScheme BE_EN => new("BE:EN");

    /// <summary>Belgian VAT number (ICD 9925). Identifier: 2 to 14 letters or digits.</summary>
    public static IdentifierScheme BE_VAT => new("BE:VAT");

    /// <summary>Bulgaria VAT number (ICD 9926).</summary>
    public static IdentifierScheme BG_VAT => new("BG:VAT");

    /// <summary>Swiss Unique Business Identification Number (ICD 0183).</summary>
    public static IdentifierScheme CH_UIDB => new("CH:UIDB");

    /// <summary>Switzerland VAT number (ICD 9927).</summary>
    public static IdentifierScheme CH_VAT => new("CH:VAT");

    /// <summary>Cyprus VAT number (ICD 9928).</summary>
    public static IdentifierScheme CY_VAT => new("CY:VAT");

    /// <summary>Czech Republic VAT number (ICD 9929).</summary>
    public static IdentifierScheme CZ_VAT => new("CZ:VAT");

    /// <summary>German Electronic Business Address (ICD 0246).</summary>
    public static IdentifierScheme DE_GEBA => new("DE:GEBA");

    /// <summary>Peppol-Leitweg-ID (ICD 0204).</summary>
    public static IdentifierScheme DE_LWID => new("DE:LWID");

    /// <summary>German VAT number (ICD 9930). Identifier: 2 to 14 letters or digits.</summary>
    public static IdentifierScheme DE_VAT => new("DE:VAT");

    /// <summary>The Danish Business Authority - CVR-number (ICD 0184). Identifier: 8 digits.</summary>
    public static IdentifierScheme DK_CVR => new("DK:CVR");

    /// <summary>The Danish Business Authority - P-number (ICD 0096). Identifier: 10 digits.</summary>
    public static IdentifierScheme DK_P => new("DK:P");

    /// <summary>The Danish Business Authority - SE-number (ICD 0198). Identifier: DK followed by 8 digits.</summary>
    public static IdentifierScheme DK_SE => new("DK:SE");

    /// <summary>Company code (ICD 0191).</summary>
    public static IdentifierScheme EE_CC => new("EE:CC");

    /// <summary>Estonia VAT number (ICD 9931).</summary>
    public static IdentifierScheme EE_VAT => new("EE:VAT");

    /// <summary>Spain VAT number (ICD 9920).</summary>
    public static IdentifierScheme ES_VAT => new("ES:VAT");

    /// <summary>OVTcode (ICD 0216). Identifier: 0037 followed by 8 digits and up to 5 letters or digits.</summary>
    public static IdentifierScheme FI_OVT2 => new("FI:OVT2");

    /// <summary>FRCTC Electronic Address (ICD 0225).</summary>
    public static IdentifierScheme FR_CTC => new("FR:CTC");

    /// <summary>
    /// System Information et Repertoire des Entreprise et des Etablissements: SIRENE (ICD 0002). Identifier: 9 digits.
    /// </summary>
    public static IdentifierScheme FR_SIRENE => new("FR:SIRENE");

    /// <summary>SIRET-CODE (ICD 0009). Identifier: 14 digits.</summary>
    public static IdentifierScheme FR_SIRET => new("FR:SIRET");

    /// <summary>French VAT number (ICD 9957). Identifier: 2 to 14 letters or digits.</summary>
    public static IdentifierScheme FR_VAT => new("FR:VAT");

    /// <summary>United Kingdom VAT number (ICD 9932). Identifier: GB followed by digits.</summary>
    public static IdentifierScheme GB_VAT => new("GB:VAT");

    /// <summary>Greece VAT number (ICD 9933).</summary>
    public static IdentifierScheme GR_VAT => new("GR:VAT");

    /// <summary>Croatia VAT number (ICD 9934).</summary>
    public static IdentifierScheme HR_VAT => new("HR:VAT");

    /// <summary>Hungary VAT number (ICD 9910).</summary>
    public static IdentifierScheme HU_VAT => new("HU:VAT");

    /// <summary>Ireland VAT number (ICD 9935).</summary>
    public static IdentifierScheme IE_VAT => new("IE:VAT");

    /// <summary>Icelandic National Registry (ICD 9917). Identifier: 10 digits.</summary>
    public static IdentifierScheme IS_KT => new("IS:KT");

    /// <summary>Icelandic identifier (ICD 0196). Identifier: 10 digits.</summary>
    public static IdentifierScheme IS_KTNR => new("IS:KTNR");

    /// <summary>CODICE FISCALE (ICD 0210).</summary>
    public static IdentifierScheme IT_CFI => new("IT:CFI");

    /// <summary>CODDEST (ICD 0205).</summary>
    public static IdentifierScheme IT_COD => new("IT:COD");

    /// <summary>Codice Univoco Unita Organizzativa iPA (ICD 0201).</summary>
    public static IdentifierScheme IT_CUUO => new("IT:CUUO");

    /// <summary>FTI - Ediforum Italia (ICD 0097).</summary>
    public static IdentifierScheme IT_FTI => new("IT:FTI");

    /// <summary>SECETI Object Identifiers (ICD 0142).</summary>
    public static IdentifierScheme IT_SECETI => new("IT:SECETI");

    /// <summary>SIA Object Identifiers (ICD 0135).</summary>
    public static IdentifierScheme IT_SIA => new("IT:SIA");

    /// <summary>PARTITA IVA (ICD 0211). Identifier: 2 to 14 letters or digits.</summary>
    public static IdentifierScheme IT_IVA => new("IT:IVA");

    /// <summary>The registered number of the qualified invoice issuer (ICD 0221).</summary>
    public static IdentifierScheme JP_IIN => new("JP:IIN");

    /// <summary>Corporate Number of The Social Security and Tax Number System (ICD 0188).</summary>
    public static IdentifierScheme JP_SST => new("JP:SST");

    /// <summary>Liechtenstein VAT number (ICD 9936).</summary>
    public static IdentifierScheme LI_VAT => new("LI:VAT");

    /// <summary>Legal entity code (ICD 0200).</summary>
    public static IdentifierScheme LT_LEC => new("LT:LEC");

    /// <summary>Lithuania VAT number (ICD 9937).</summary>
    public static IdentifierScheme LT_VAT => new("LT:VAT");

    /// <summary>Register of legal persons (ICD 0240).</summary>
    public static IdentifierScheme LU_MAT => new("LU:MAT");

    /// <summary>Luxemburg VAT number (ICD 9938).</summary>
    public static IdentifierScheme LU_VAT => new("LU:VAT");

    /// <summary>Unified registration number (ICD 0218).</summary>
    public static IdentifierScheme LV_URN => new("LV:URN");

    /// <summary>Latvia VAT number (ICD 9939).</summary>
    public static IdentifierScheme LV_VAT => new("LV:VAT");

    /// <summary>Monaco VAT number (ICD 9940).</summary>
    public static IdentifierScheme MC_VAT => new("MC:VAT");

    /// <summary>Montenegro VAT number (ICD 9941).</summary>
    public static IdentifierScheme ME_VAT => new("ME:VAT");

    /// <summary>North Macedonia VAT number (ICD 9942).</summary>
    public static IdentifierScheme MK_VAT => new("MK:VAT");

    /// <summary>Malta VAT number (ICD 9943).</summary>
    public static IdentifierScheme MT_VAT => new("MT:VAT");

    /// <summary>National e-Invoicing Framework (ICD 0230).</summary>
    public static IdentifierScheme MY_EIF => new("MY:EIF");

    /// <summary>Tax Identification (ICD 0244).</summary>
    public static IdentifierScheme NG_TID => new("NG:TID");

    /// <summary>
    /// Vereniging van Kamers van Koophandel en Fabrieken in Nederland Scheme (ICD 0106). Identifier: 8 to 17 digits.
    /// </summary>
    public static IdentifierScheme NL_KVK => new("NL:KVK");

    /// <summary>Organisatie-identificatienummer (ICD 0190).</summary>
    public static IdentifierScheme NL_OINO => new("NL:OINO");

    /// <summary>Netherlands VAT number (ICD 9944). Identifier: 2 to 14 letters or digits.</summary>
    public static IdentifierScheme NL_VAT => new("NL:VAT");

    /// <summary>Organisasjonsnummer (ICD 0192). Identifier: 9 digits.</summary>
    public static IdentifierScheme NO_ORG => new("NO:ORG");

    /// <summary>Norwegian VAT number (ICD 9909).</summary>
    public static IdentifierScheme NO_VAT => new("NO:VAT");

    /// <summary>
    /// Oman Value Added Tax Identification Number (VATIN) (ICD 0248). Identifier: OM followed by 10 digits.
    /// </summary>
    public static IdentifierScheme OM_VAT => new("OM:VAT");

    /// <summary>Poland VAT number (ICD 9945).</summary>
    public static IdentifierScheme PL_VAT => new("PL:VAT");

    /// <summary>Portugal VAT number (ICD 9946).</summary>
    public static IdentifierScheme PT_VAT => new("PT:VAT");

    /// <summary>Romania VAT number (ICD 9947).</summary>
    public static IdentifierScheme RO_VAT => new("RO:VAT");

    /// <summary>Serbia VAT number (ICD 9948).</summary>
    public static IdentifierScheme RS_VAT => new("RS:VAT");

    /// <summary>Organisationsnummer (ICD 0007). Identifier: 10 digits.</summary>
    public static IdentifierScheme SE_ORGNR => new("SE:ORGNR");

    /// <summary>Singapore Nationwide E-Invoice Framework (ICD 0195).</summary>
    public static IdentifierScheme SG_UEN => new("SG:UEN");

    /// <summary>Slovenia VAT number (ICD 9949).</summary>
    public static IdentifierScheme SI_VAT => new("SI:VAT");

    /// <summary>Tax identification number (ICD 0245).</summary>
    public static IdentifierScheme SK_DIC => new("SK:DIC");

    /// <summary>Slovakia VAT number (ICD 9950).</summary>
    public static IdentifierScheme SK_VAT => new("SK:VAT");

    /// <summary>San Marino VAT number (ICD 9951).</summary>
    public static IdentifierScheme SM_VAT => new("SM:VAT");

    /// <summary>Turkey VAT number (ICD 9952).</summary>
    public static IdentifierScheme TR_VAT => new("TR:VAT");

    /// <summary>US Employer ID Number (ICD 9959).</summary>
    public static IdentifierScheme US_EIN => new("US:EIN");

    /// <summary>Holy See (Vatican City State) VAT number (ICD 9953).</summary>
    public static IdentifierScheme VA_VAT => new("VA:VAT");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

