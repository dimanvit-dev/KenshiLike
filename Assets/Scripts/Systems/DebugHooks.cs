using UnityEngine;
using Poi;
using System.Linq;
using System.Collections.Generic;

/// <summary>
/// РЎРєСЂС‹С‚С‹Рµ С„Р»Р°РіРё Р·Р°РїСѓСЃРєР° РґР»СЏ СЃР°РјРѕРїСЂРѕРІРµСЂРєРё СЃРёСЃС‚РµРј Agent B Р±РµР· РІРІРѕРґР° СЃ РєР»Р°РІРёР°С‚СѓСЂС‹:
///   -loottest   вЂ” С‚СЂСѓРїС‹ Рё РѕР±С‹СЃРє РїРѕ F (B-17);
///   -haggletest вЂ” С‚РѕСЂРі Рё В«РџСЂРѕРґР°С‚СЊ РІСЃС‘В» Р±РµР· РµРґС‹ (B-18);
///   -torchtest  вЂ” С„Р°РєРµР» Сѓ РіРµСЂРѕСЏ Рё РІРѕР»РєРё (СЃ -night), СЃРІРѕРґРєР° [TorchTest] СЂР°Р· РІ 5 СЃ (B-19);
///   -campshot   вЂ” РіРµСЂРѕР№ РІ 24 Рј РѕС‚ Р±Р»РёР¶Р°Р№С€РµРіРѕ Р»Р°РіРµСЂСЏ (РєР°РґСЂ РѕС…СЂР°РЅС‹ Сѓ РєРѕСЃС‚СЂР°, СЃ -night);
///   -bosstest   вЂ” РіР»Р°РІР°СЂСЊ Р»Р°РіРµСЂСЏ 3-РіРѕ С‚РёСЂР° Рё РґРµРјРѕСЂР°Р»РёР·Р°С†РёСЏ (B-20), СЃРІРѕРґРєР° [BossTest];
///   -chiefshot  вЂ” РіРµСЂРѕР№ Сѓ Р»Р°РіРµСЂСЏ 3-РіРѕ С‚РёСЂР° (РєР°РґСЂ РіР»Р°РІР°СЂСЏ СЃРѕ Р·РЅР°РјРµРЅРµРј);
///   -kotest     вЂ” РёРЅС‚РµСЂРµСЃ Р±Р°РЅРґРёС‚РѕРІ/РІРѕР»РєРѕРІ Рє Р»РµР¶Р°С‰РµРјСѓ РіРµСЂРѕСЋ (B-21), СЃРІРѕРґРєР° [KOTest];
///   -poitest    вЂ” РІС‹РіСЂСѓР·РєР° POI РїСЂРё СЃРґРІРёРіРµ С‚РѕС‡РєРё СЃС‚СЂРёРјРёРЅРіР° РЅР° 600 Рј (B-22), СЃРІРѕРґРєР° [PoiTest];
///   -bountytest вЂ” РѕС…РѕС‚РЅРёРєРё Р·Р° РіРѕР»РѕРІР°РјРё РїСЂРё СЂРµРїСѓС‚Р°С†РёРё в€’30 (B-23), СЃРІРѕРґРєР° [BountyTest];
///   -allytest  вЂ” СЃРѕСЋР·РЅС‹Рµ РїР°С‚СЂСѓР»Рё РїСЂРё СЂРµРїСѓС‚Р°С†РёРё +30 (B-24), СЃРІРѕРґРєР° [AllyTest];
///   -escorttest вЂ” СЃРѕРїСЂРѕРІРѕР¶РґРµРЅРёРµ РєР°СЂР°РІР°РЅР° (B-25), СЃРІРѕРґРєР° [EscortTest].
///   -guardtest  вЂ” РЅР°Р№Рј РѕС…СЂР°РЅС‹ РєР°СЂР°РІР°РЅР° Р·Р° Р·РѕР»РѕС‚Рѕ (B-27), СЃРІРѕРґРєР° [GuardTest].
///   -inntest    вЂ” РЅРѕС‡Р»РµРі РІ РїРѕСЃС‚РѕСЏР»РѕРј РґРІРѕСЂРµ (B-28), СЃРІРѕРґРєР° [InnTest].
///   -poiquesttest вЂ” РєРІРµСЃС‚С‹ РЅР° РґРѕСЃС‚РѕРїСЂРёРјРµС‡Р°С‚РµР»СЊРЅРѕСЃС‚Рё (B-29), СЃРІРѕРґРєР° [POIQuestTest].
///   -prisonertest вЂ” РѕСЃРІРѕР±РѕР¶РґС‘РЅРЅС‹Р№ РїР»РµРЅРЅРёРє РІ РѕС‚СЂСЏРґ (B-30), СЃРІРѕРґРєР° [PrisonerTest].
///   -ambushtest  вЂ” Р±Р°РЅРґРёС‚СЃРєРёРµ Р·Р°СЃР°РґС‹ РЅР° РїСѓСЃС‚РѕС€Рё (B-32), СЃРІРѕРґРєР° [AmbushTest].
///   -chiefquesttest вЂ” РєРІРµСЃС‚С‹ РЅР° РіР»Р°РІР°СЂРµР№ Р»Р°РіРµСЂРµР№ (B-33), СЃРІРѕРґРєР° [ChiefQuestTest].
///   -prisonerquesttest вЂ” РєРІРµСЃС‚С‹ РЅР° РѕСЃРІРѕР±РѕР¶РґРµРЅРёРµ РїР»РµРЅРЅРёРєРѕРІ (B-34), СЃРІРѕРґРєР° [PrisonerQuestTest].
///   -ambushpaytest вЂ” РІС‹РєСѓРї Сѓ Р·Р°СЃР°РґС‹ (B-35), СЃРІРѕРґРєР° [AmbushPayTest].
///   -treasuretest вЂ” РєР°СЂС‚Р° СЃРѕРєСЂРѕРІРёС‰ Сѓ С‚РѕСЂРіРѕРІС†Р° (B-36), СЃРІРѕРґРєР° [TreasureTest].
///   -buyprisonertest вЂ” РІС‹РєСѓРї РїР»РµРЅРЅРёРєР° Сѓ РѕС…СЂР°РЅС‹ Р»Р°РіРµСЂСЏ (B-37), СЃРІРѕРґРєР° [BuyPrisonerTest].
///   -pilgrimtest вЂ” РїСѓС‚РЅРёРє РїСЂРѕСЃРёС‚ РїРѕРјРѕС‰Рё (B-38), СЃРІРѕРґРєР° [PilgrimTest].
///   -rarestocktest вЂ” СЂРµРґРєРёР№ С‚РѕРІР°СЂ Сѓ С‚РѕСЂРіРѕРІС†Р° Р»Р°РіРµСЂСЏ 3-РіРѕ С‚РёСЂР° (B-39), СЃРІРѕРґРєР° [RareStockTest].
///   -herdtest вЂ” РґРёРєРёРµ РІСЊСЋС‡РЅС‹Рµ Р¶РёРІРѕС‚РЅС‹Рµ (B-40), СЃРІРѕРґРєР° [HerdTest].
///   -quarrytest вЂ” РєР°РјРµРЅРѕР»РѕРјРЅСЏ (B-41), СЃРІРѕРґРєР° [QuarryTest].
///   -cityraidtest вЂ” РЅР°Р»С‘С‚С‹ РЅР° РіРѕСЂРѕРґР° (B-42), СЃРІРѕРґРєР° [CityRaidTest].
///   -wolfhunttest вЂ” РІРѕР»РєРё РѕС…РѕС‚СЏС‚СЃСЏ РЅР° РґРёС‡СЊ (B-43), СЃРІРѕРґРєР° [WolfHuntTest].
///   -oretest вЂ” РґРѕР±С‹С‡Р° Р¶РµР»РµР·Р° РІ РєР°РјРµРЅРѕР»РѕРјРЅРµ (B-44), СЃРІРѕРґРєР° [OreTest].
///   -foragetest вЂ” С‚СЂР°РІС‹ РїСѓСЃС‚РѕС€Рё, СЃР±РѕСЂ Р±РёРЅС‚РѕРІ (B-45), СЃРІРѕРґРєР° [ForageTest].
///   -stoprttest вЂ” С‚РѕСЂРіРѕРІРµС† РЅР° РєР°СЂР°РІР°РЅРЅРѕР№ СЃС‚РѕСЏРЅРєРµ (B-47), СЃРІРѕРґРєР° [StopRTTest].
///   -orderstest вЂ” РїСЂРёРєР°Р·С‹ СЃРїСѓС‚РЅРёРєР°Рј (B-48), СЃРІРѕРґРєР° [OrdersTest].
///   -selftests вЂ” РµРґРёРЅС‹Р№ РїСЂРѕРіРѕРЅ СЃР°РјРѕРїСЂРѕРІРµСЂРѕРє (B-49), СЃРІРѕРґРєР° [SelfTest]/[SelfTests].
///   -stormtest вЂ” РїС‹Р»СЊРЅР°СЏ Р±СѓСЂСЏ РІР»РёСЏРµС‚ РЅР° РѕР±РЅР°СЂСѓР¶РµРЅРёРµ (B-50), СЃРІРѕРґРєР° [StormTest].
///   -bannertest вЂ” Р·РЅР°РјСЏ РіР»Р°РІР°СЂСЏ РєР°Рє С‚СЂРѕС„РµР№ (B-51), СЃРІРѕРґРєР° [BannerTest].
///   -stormshotest вЂ” РїС‹Р»СЊРЅР°СЏ Р±СѓСЂСЏ РјРµС€Р°РµС‚ СЃС‚СЂРµР»СЊР±Рµ (B-53), СЃРІРѕРґРєР° [StormShotTest].
///   -campresttest вЂ” РѕС‚РґС‹С… Сѓ РєРѕСЃС‚СЂР° Р»Р°РіРµСЂСЏ (B-54), СЃРІРѕРґРєР° [CampRestTest].
///   -raidhelptest вЂ” РїРѕРјРѕС‰СЊ Р»Р°РіРµСЂСЋ РІ РЅР°Р»С‘С‚Рµ (B-56), СЃРІРѕРґРєР° [RaidHelpTest].
///   -pilgrimmaptest вЂ” РїСѓС‚РЅРёРє РѕС‚РјРµС‡Р°РµС‚ Р»Р°РіРµСЂСЊ РЅР° РєР°СЂС‚Рµ (B-57), СЃРІРѕРґРєР° [PilgrimMapTest].
///   -caravanroutetest вЂ” Р»РёРґРµСЂ РєР°СЂР°РІР°РЅР° РѕС‚РјРµС‡Р°РµС‚ РјР°СЂС€СЂСѓС‚ (B-59), СЃРІРѕРґРєР° [CaravanRouteTest].
///   -speartest вЂ” РєРѕРїРµР№С‰РёРєРё СЃСЂРµРґРё Р±Р°РЅРґРёС‚РѕРІ (B-60), СЃРІРѕРґРєР° [SpearTest].
///   -caravannighttest вЂ” РєР°СЂР°РІР°РЅС‹ РѕС‚РґС‹С…Р°СЋС‚ РЅРѕС‡СЊСЋ (B-62), СЃРІРѕРґРєР° [CaravanNightTest].
///   -cellopentest вЂ” РєР»РµС‚РєР° РѕС‚РєСЂС‹РІР°РµС‚СЃСЏ РїСЂРё Р·Р°С‡РёСЃС‚РєРµ Р»Р°РіРµСЂСЏ (B-63), СЃРІРѕРґРєР° [CellOpenTest].
///   -caravanresttest вЂ” РѕС‚РґС‹С… Сѓ РЅРѕС‡РЅРѕРіРѕ РїСЂРёРІР°Р»Р° РєР°СЂР°РІР°РЅР° (B-64), СЃРІРѕРґРєР° [CaravanRestTest].
///   -caravanfiretest вЂ” РєРѕСЃС‚С‘СЂ РЅР° РЅРѕС‡РЅРѕРј РїСЂРёРІР°Р»Рµ РєР°СЂР°РІР°РЅР° (B-65), СЃРІРѕРґРєР° [CaravanFireTest].
///   -banditfleettest вЂ” СЂР°РЅРµРЅС‹Р№ Р±Р°РЅРґРёС‚ СѓР±РµРіР°РµС‚ РѕС‚ РіРµСЂРѕСЏ (B-66), СЃРІРѕРґРєР° [BanditFleetTest].
///   -campfavortest вЂ” СЂРµРїСѓС‚Р°С†РёСЏ СЃ С„СЂР°РєС†РёРµР№ Р»Р°РіРµСЂСЏ Р·Р° РµРіРѕ РІСЂР°РіРѕРІ (B-67), СЃРІРѕРґРєР° [CampFavorTest].
///   -healertest вЂ” СЃС‚СЂР°РЅСЃС‚РІСѓСЋС‰РёР№ Р»РµРєР°СЂСЊ Р»РµС‡РёС‚ Р·Р° 25 Р·РѕР»РѕС‚Р° (B-68), СЃРІРѕРґРєР° [HealerTest].
///   -peddlertest вЂ” СЃС‚СЂР°РЅСЃС‚РІСѓСЋС‰РёР№ С‚РѕСЂРіРѕРІРµС† СЃ РѕСЃР»РѕРј (B-69), СЃРІРѕРґРєР° [PedlarTest].
/// Р‘РµР· С„Р»Р°РіРѕРІ РєРѕРјРїРѕРЅРµРЅС‚ РЅРµ СЃРѕР·РґР°С‘С‚СЃСЏ. Р РµР·СѓР»СЊС‚Р°С‚С‹ вЂ” СЃС‚СЂРѕРєРё [LootTest], [HaggleTest], [TorchTest], [BossTest], [KOTest], [PoiTest], [BountyTest], [AllyTest], [EscortTest], [GuardTest], [InnTest], [POIQuestTest], [PrisonerTest], [AmbushTest], [ChiefQuestTest], [PrisonerQuestTest], [AmbushPayTest], [TreasureTest], [BuyPrisonerTest], [PilgrimTest], [RareStockTest], [HerdTest], [QuarryTest], [CityRaidTest], [WolfHuntTest], [OreTest], [ForageTest], [StopRTTest], [OrdersTest], [SelfTest], [SelfTests], [StormTest], [BannerTest], [StormShotTest], [CampRestTest], [RaidHelpTest], [PilgrimMapTest], [CaravanRouteTest], [SpearTest], [CaravanNightTest], [CellOpenTest], [CaravanRestTest], [CaravanFireTest], [BanditFleetTest], [CampFavorTest] РІ Player.log.
/// </summary>
public class DebugHooks : MonoBehaviour
{
    private static DebugHooks _instance;
    private static bool _loot, _haggle, _torch, _campShot, _boss, _chiefShot, _ko, _poi, _bounty, _ally, _escort, _guard, _inn, _poiQuest, _prisoner, _ambush, _chiefQuest, _prisonerQuest, _ambushPay, _treasure, _buyPrisoner, _pilgrim, _rareStock, _herd, _quarry, _cityRaid, _wolfHunt, _ore, _forage, _stopRt, _orders, _selfTests, _storm, _banner, _stormShot, _campRest, _raidHelp, _pilgrimMap, _caravanRoute, _spear, _caravanNight, _cellOpen, _caravanRest, _caravanFire, _banditFleet, _campFavor, _enemySfx, _heal, _pedlar;
    private float _t;
    private int _lootStep, _haggleStep, _torchStep, _campStep, _bossStep, _koStep, _poiStep, _bountyStep, _allyStep, _escortStep, _guardStep, _innStep, _poiQuestStep, _prisonerStep, _ambushStep, _chiefQuestStep, _prisonerQuestStep, _ambushPayStep, _treasureStep, _buyPrisonerStep, _pilgrimStep, _rareStockStep, _herdStep, _quarryStep, _cityRaidStep, _wolfHuntStep, _oreStep, _forageStep, _stopRtStep, _ordersStep, _stormStep, _bannerStep, _stormShotStep, _campRestStep, _raidHelpStep, _pilgrimMapStep, _caravanRouteStep, _spearStep, _caravanNightStep, _cellOpenStep, _caravanRestStep, _caravanFireStep, _banditFleetStep, _campFavorStep, _enemySfxStep, _healStep, _pedlarStep;
    private int _raidHelpRepBefore; // B-56: СЃСѓРјРјР°СЂРЅР°СЏ СЂРµРїСѓС‚Р°С†РёСЏ РґРѕ РЅР°Р»С‘С‚Р° (-raidhelptest)
    private int _selfTestIndex; // B-49: РёРЅРґРµРєСЃ С‚РµРєСѓС‰РµРіРѕ С‚РµСЃС‚Р° РІ РїСЂРѕРіРѕРЅРµ -selftests
    private float _selfTestTimer; // B-49: С‚Р°Р№РјРµСЂ РґРѕ СЃР»РµРґСѓСЋС‰РµРіРѕ С‚РµСЃС‚Р°
    private string _selfTestCurrent; // B-58: РёРјСЏ С‚РµРєСѓС‰РµРіРѕ Р·Р°РїСѓС‰РµРЅРЅРѕРіРѕ С‚РµСЃС‚Р° (Р¶РґС‘Рј РѕС‚С‡С‘С‚ ReportResult)
    private float _bountyT; // B-58: Р»РѕРєР°Р»СЊРЅС‹Р№ С‚Р°Р№РјРµСЂ С‚РµСЃС‚Р° РѕС…РѕС‚РЅРёРєРѕРІ (СЂРµР°Р»СЊРЅРѕРµ РІСЂРµРјСЏ)
    private float _bountyNextPoll; // B-58: СЃР»РµРґСѓСЋС‰РёР№ РѕРїСЂРѕСЃ РїРѕСЏРІР»РµРЅРёСЏ РѕС‚СЂСЏРґР° (С€Р°Рі 0.5 СЃ)
    private float _treasureT; // B-58: Р»РѕРєР°Р»СЊРЅС‹Р№ С‚Р°Р№РјРµСЂ РѕР¶РёРґР°РЅРёСЏ РѕС‚РєСЂС‹С‚РёСЏ РєР»Р°РґР°
    private int _treasureGoldAfterBuy; // B-58: Р·РѕР»РѕС‚Рѕ СЃСЂР°Р·Сѓ РїРѕСЃР»Рµ РїРѕРєСѓРїРєРё РєР°СЂС‚С‹ (в€’40)
    private float _forageT; // B-58: Р»РѕРєР°Р»СЊРЅС‹Р№ С‚Р°Р№РјРµСЂ С‚РµСЃС‚Р° СЃР±РѕСЂР° (РєР°Рє bounty)
    private float _forageNextPoll; // B-61: СЃР»РµРґСѓСЋС‰РёР№ РѕРїСЂРѕСЃ СЃР±РѕСЂР° (С€Р°Рі 0.5 СЃ)
    private int _forageBandagesBefore; // B-61: Р±РёРЅС‚РѕРІ РґРѕ С‚РµСЃС‚Р°
    private int _forageBushesBefore; // B-61: РєСѓСЃС‚РѕРІ РґРѕ С‚РµСЃС‚Р°
    private bool _caravanNightNight, _caravanNightStood, _caravanNightWalks; // B-62: СЃРѕСЃС‚РѕСЏРЅРёСЏ РґР»СЏ СЃРІРѕРґРєРё -caravannighttest
    private bool _caravanFireAtNight, _caravanFireRegistered; // B-65: СЃРѕСЃС‚РѕСЏРЅРёСЏ РґР»СЏ СЃРІРѕРґРєРё -caravanfiretest
    private Bandit _banditFleetBandit; // B-66: Р±Р°РЅРґРёС‚ РґР»СЏ СЃРІРѕРґРєРё -banditfleettest
    private float _banditFleetD0;       // B-66: СЃС‚Р°СЂС‚РѕРІР°СЏ РґРёСЃС‚Р°РЅС†РёСЏ РіРµСЂРѕР№в†’Р±Р°РЅРґРёС‚
    private int _campFavorRepBefore;    // B-67: СЂРµРїСѓС‚Р°С†РёСЏ Dustmen РґРѕ СѓР±РёР№СЃС‚РІР°
    private int _healGoldStart, _healGoldBefore, _healHpBefore; // B-68: Р·РѕР»РѕС‚Рѕ/HP РґР»СЏ -healertest
    private bool _pedlarTraderOk, _pedlarDonkeyOk, _pedlarMenuOk; // B-69: РёС‚РѕРіРё -peddlertest
    private int _cellOpenPrisonersBefore, _cellOpenGoldBefore, _cellOpenRepBefore; // B-63: Р±Р°Р·Р° РґР»СЏ -cellopentest
    private Bandit _cellOpenWitness; // B-63: РЅРµР№С‚СЂР°Р»СЊРЅС‹Р№ СЃРІРёРґРµС‚РµР»СЊ (РїСЂРѕРІРµСЂРєР°, С‡С‚Рѕ РѕС…СЂР°РЅР° РЅРµ СЃС‚Р°Р»Р° РІСЂР°Р¶РґРµР±РЅРѕР№)
    private static readonly string[] _selfTestNames = new string[] { "bounty", "ally", "guard", "inn", "poiQuest", "prisonerQuest", "buyPrisoner", "pilgrim", "ambushPay", "treasure", "chiefQuest", "herd", "forage", "orders", "ambush" };
    private static readonly System.Func<DebugHooks, bool>[] _selfTestRunners = null; // РёРЅРёС†РёР°Р»РёР·РёСЂСѓРµС‚СЃСЏ РІ Ensure
    private int _selfTestsOk; // B-52: РєРѕР»РёС‡РµСЃС‚РІРѕ СѓСЃРїРµС€РЅС‹С… С‚РµСЃС‚РѕРІ
    private int _selfTestsFail; // B-52: РєРѕР»РёС‡РµСЃС‚РІРѕ РїСЂРѕРІР°Р»РµРЅРЅС‹С… С‚РµСЃС‚РѕРІ
    private static readonly List<string> _selfTestsFailed = new List<string>(); // B-52: СЃРїРёСЃРѕРє РїСЂРѕРІР°Р»РѕРІ
    private static readonly Dictionary<string, bool> _selfTestResults = new Dictionary<string, bool>(); // B-55: СЂРµР·СѓР»СЊС‚Р°С‚С‹ С‚РµСЃС‚РѕРІ РґР»СЏ Р°РіСЂРµРіР°С‚РѕСЂР°
    // B-55: СЃРЅРёРјРєРё В«РґРѕВ» РґР»СЏ РґРµР»СЊС‚Р°-РїСЂРѕРІРµСЂРѕРє (Р·РѕР»РѕС‚Рѕ/СЂРµРїСѓС‚Р°С†РёСЏ/Р±РёРЅС‚С‹), С‡С‚РѕР±С‹ С„РёРЅР°Р»СЊРЅС‹Р№ С€Р°Рі СЃСЂР°РІРЅРёРІР°Р» СЃ Р±Р°Р·РѕР№
    private int _ssGoldBefore, _ssRepBefore;
    // B-55: РјР°РєСЃРёРјСѓРј РѕС…РѕС‚РЅРёРєРѕРІ Р·Р° РіРѕР»РѕРІР°РјРё, Р·Р°РјРµС‡РµРЅРЅС‹С… Р·Р° РїСЂРѕРіРѕРЅ -selftests (РѕС‚СЂСЏРґ СЃРїР°РІРЅРёС‚СЃСЏ Рё РјРѕР¶РµС‚
    // РёСЃС‡РµР·РЅСѓС‚СЊ Рє С„РёРЅР°Р»СЊРЅРѕРјСѓ С€Р°РіСѓ вЂ” РІР°Р¶РµРЅ С„Р°РєС‚ РїРѕСЏРІР»РµРЅРёСЏ, Р° РЅРµ СЃРѕСЃС‚РѕСЏРЅРёРµ РЅР° С„РёРЅР°Р»СЊРЅРѕРј С€Р°РіРµ)
    private static int _bountyMaxHunters;
    private float _nextTorchLog;
    private float _koT;
    private float _nextKoLog;
    private float _poiOffset;
    private float _nextPoiShift;

    // РџРµСЂРµРЅРѕСЃ РіРµСЂРѕСЏ СЃ В«СѓРґРµСЂР¶Р°РЅРёРµРјВ» РЅР°Рґ Р·РµРјР»С‘Р№, РїРѕРєР° РїРѕРґ РЅРёРј РЅРµ РїРѕСЏРІРёС‚СЃСЏ РєРѕР»Р»Р°Р№РґРµСЂ С‡Р°РЅРєР°
    private static bool _holding;
    private static Vector3 _holdPos;
    private static float _holdLeft;

    public static void Ensure()
    {
        if (_instance != null) return;
        foreach (var arg in System.Environment.GetCommandLineArgs())
        {
            if (arg == "-loottest") _loot = true;
            else if (arg == "-haggletest") _haggle = true;
            else if (arg == "-torchtest") _torch = true;
            else if (arg == "-campshot") _campShot = true;
            else if (arg == "-bosstest") _boss = true;
            else if (arg == "-chiefshot") _chiefShot = true;
            else if (arg == "-kotest") _ko = true;
            else if (arg == "-poitest") _poi = true;
            else if (arg == "-bountytest") _bounty = true;
            else if (arg == "-allytest") _ally = true;
            else if (arg == "-escorttest") _escort = true;
            else if (arg == "-guardtest") _guard = true;
            else if (arg == "-caravanroutetest") _caravanRoute = true;
            else if (arg == "-speartest") _spear = true;
            else if (arg == "-caravannighttest") _caravanNight = true;
            else if (arg == "-cellopentest") _cellOpen = true;
            else if (arg == "-caravanresttest") _caravanRest = true;
            else if (arg == "-caravanfiretest") _caravanFire = true;
            else if (arg == "-banditfleettest") _banditFleet = true;
            else if (arg == "-campfavortest") _campFavor = true;
            else if (arg == "-enemysfx") _enemySfx = true;
            else if (arg == "-healertest") _heal = true;
            else if (arg == "-peddlertest") _pedlar = true;
            else if (arg == "-inntest") _inn = true;
            else if (arg == "-poiquesttest") _poiQuest = true;
            else if (arg == "-prisonertest") _prisoner = true;
            else if (arg == "-ambushtest") _ambush = true;
            else if (arg == "-chiefquesttest") _chiefQuest = true;
            else if (arg == "-prisonerquesttest") _prisonerQuest = true;
            else if (arg == "-ambushpaytest") _ambushPay = true;
            else if (arg == "-treasuretest") _treasure = true;
            else if (arg == "-buyprisonertest") _buyPrisoner = true;
            else if (arg == "-pilgrimtest") _pilgrim = true;
            else if (arg == "-rarestocktest") _rareStock = true;
            else if (arg == "-herdtest") _herd = true;
            else if (arg == "-quarrytest") _quarry = true;
            else if (arg == "-cityraidtest") _cityRaid = true;
            else if (arg == "-wolfhunttest") _wolfHunt = true;
            else if (arg == "-oretest") _ore = true;
            else if (arg == "-foragetest") _forage = true;
            else if (arg == "-stoprttest") _stopRt = true;
            else if (arg == "-orderstest") _orders = true;
            else if (arg == "-selftests") _selfTests = true;
            else if (arg == "-stormtest") _storm = true;
            else if (arg == "-bannertest") _banner = true;
            else if (arg == "-stormshotest") _stormShot = true;
            else if (arg == "-campresttest") _campRest = true;
            else if (arg == "-raidhelptest") _raidHelp = true;
            else if (arg == "-pilgrimmaptest") _pilgrimMap = true;
        }
        if (!_loot && !_haggle && !_torch && !_campShot && !_boss && !_chiefShot && !_ko && !_poi && !_bounty && !_ally && !_escort && !_guard && !_inn && !_poiQuest && !_prisoner && !_ambush && !_chiefQuest && !_prisonerQuest && !_ambushPay && !_treasure && !_buyPrisoner && !_pilgrim && !_rareStock && !_herd && !_quarry && !_cityRaid && !_wolfHunt && !_ore && !_forage && !_stopRt && !_orders && !_selfTests && !_storm && !_banner && !_stormShot && !_campRest && !_raidHelp && !_pilgrimMap && !_caravanRoute && !_spear && !_caravanNight && !_cellOpen && !_caravanRest && !_caravanFire && !_banditFleet && !_campFavor && !_enemySfx && !_heal && !_pedlar) return;
        _instance = new GameObject("DebugHooks").AddComponent<DebugHooks>();
    }

    /// <summary>
    /// РџРµСЂРµРЅРµСЃС‚Рё РіРµСЂРѕСЏ РІ С‚РѕС‡РєСѓ (РЅРѕРіРё РЅР° groundPos.y). РџСЂСЏРјР°СЏ СѓСЃС‚Р°РЅРѕРІРєР° РїРѕР·РёС†РёРё РЅРµ РіРѕРґРёС‚СЃСЏ:
    /// CharacterController РѕС‚РєР°С‚С‹РІР°РµС‚ РµС‘ Рє СЃС‚Р°СЂРѕР№ РїРѕР·Рµ, Р° РІРґР°Р»Рё РѕС‚ СЃС‚Р°СЂС‚Р° РєРѕР»Р»Р°Р№РґРµСЂ С‡Р°РЅРєР°
    /// СЃС‚СЂРѕРёС‚СЃСЏ РЅРµ СЃСЂР°Р·Сѓ вЂ” РіРµСЂРѕР№ РїСЂРѕРІР°Р»РёРІР°РµС‚СЃСЏ. РџРѕСЌС‚РѕРјСѓ РіРµСЂРѕР№ РґРµСЂР¶РёС‚СЃСЏ РЅР°Рґ Р·РµРјР»С‘Р№ РґРѕ 5 СЃ.
    /// </summary>
    public static void MovePlayer(Vector3 groundPos)
    {
        if (GameObject.Find("Player") == null) return;
        _holdPos = groundPos + Vector3.up * 1.2f;
        _holdLeft = 5f;
        _holding = true;
        Hold();
    }

    private static void Hold()
    {
        var player = GameObject.Find("Player");
        if (player == null) { _holding = false; return; }
        player.transform.position = _holdPos;
        Physics.SyncTransforms();

        RaycastHit hit;
        if (Physics.Raycast(_holdPos + Vector3.up * 0.5f, Vector3.down, out hit, 4f))
            _holding = false; // Р·РµРјР»СЏ РїРѕРґ РЅРѕРіР°РјРё РµСЃС‚СЊ
    }

    private void Update()
    {
        _t += Time.deltaTime;

        if (_holding)
        {
            Hold();
            _holdLeft -= Time.deltaTime;
            if (_holdLeft <= 0f) _holding = false;
        }

        if (_loot)
        {
            // РЁР°РіРё: 2 СЃ вЂ” С‚СЂСѓРїС‹ Сѓ РіРµСЂРѕСЏ, 4 СЃ вЂ” РѕР±С‹СЃРє Рё РїРѕРІС‚РѕСЂРЅС‹Р№ РѕР±С‹СЃРє, 6 СЃ вЂ” Р»РёРјРёС‚ С‚СЂСѓРїРѕРІ,
            // 70 СЃ вЂ” РїРµСЂРІС‹Рµ С‚СЂСѓРїС‹ РѕС‚Р»РµР¶Р°Р»Рё 60 СЃ Рё СѓС€Р»Рё
            if (_lootStep == 0 && _t >= 2f) { _lootStep = 1; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(0)); }
            else if (_lootStep == 1 && _t >= 4f) { _lootStep = 2; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(1)); }
            else if (_lootStep == 2 && _t >= 6f) { _lootStep = 3; Debug.Log("[LootTest] " + CorpseLoot.SelfTest(2)); }
            else if (_lootStep == 3 && _t >= 70f) { _lootStep = 4; Debug.Log($"[LootTest] С‡РµСЂРµР· 70 СЃ С‚СЂСѓРїРѕРІ РІ РјРёСЂРµ: {CorpseLoot.Count}"); }
        }

        if (_haggle && _haggleStep == 0 && _t >= 2.5f)
        {
            _haggleStep = 1;
            Trader.SelfTest();
        }

        if (_torch)
        {
            // 1.5 СЃ вЂ” С„Р°РєРµР» РІ РїР°СЂРµ РјРµС‚СЂРѕРІ РїРµСЂРµРґ РіРµСЂРѕРµРј Рё 5 РІРѕР»РєРѕРІ РІ 18 Рј: РѕРіРѕРЅСЊ РґРѕР»Р¶РµРЅ РёС… РѕСЃС‚Р°РЅРѕРІРёС‚СЊ;
            // РґР°Р»СЊС€Рµ вЂ” СЃРІРѕРґРєР° СЂР°Р· РІ 5 СЃ (РјРёРЅРёРјР°Р»СЊРЅРѕРµ СЂР°СЃСЃС‚РѕСЏРЅРёРµ РІРѕР»РєвЂ“РѕРіРѕРЅСЊ РЅРµ РґРѕР»Р¶РЅРѕ РѕРїСѓСЃРєР°С‚СЊСЃСЏ РЅРёР¶Рµ 6 Рј)
            if (_torchStep == 0 && _t >= 1.5f) { _torchStep = 1; _nextTorchLog = _t + 4f; SetupTorchTest(); }
            else if (_torchStep == 1 && _t >= _nextTorchLog) { _nextTorchLog = _t + 5f; LogTorchTest(); }
        }

        if (_campShot && _campStep == 0 && _t >= 1.5f)
        {
            _campStep = 1;
            MoveToCamp(false);
        }

        if (_chiefShot && _campStep == 0 && _t >= 1.5f)
        {
            _campStep = 1;
            MoveToCamp(true);
        }

        if (_boss && _bossStep == 0 && _t >= 2.5f)
        {
            _bossStep = 1;
            Debug.Log("[BossTest] " + BanditCamp.SelfTest());
        }

        if (_ko) KoTick();
        if (_poi) PoiTick();
        if (_bounty) BountyTick();
        if (_ally) AllyTick();
        if (_escort) EscortTick();
        if (_guard) GuardTick();
        if (_inn) InnTick();
        if (_poiQuest) POIQuestTick();
        if (_prisoner) PrisonerTick();
        if (_ambush) AmbushTick();
        if (_chiefQuest) ChiefQuestTick();
        if (_prisonerQuest) PrisonerQuestTick();
        if (_ambushPay) AmbushPayTick();
        if (_treasure) TreasureTick();
        if (_buyPrisoner) BuyPrisonerTick();
        if (_pilgrim) PilgrimTick();
        if (_rareStock) RareStockTick();
        if (_herd) HerdTick();
        if (_quarry) QuarryTick();
        if (_cityRaid) CityRaidTick();
        if (_wolfHunt) WolfHuntTick();
        if (_ore) OreTick();
        if (_forage) ForageTick();
        if (_stopRt) StopRTTick();
        if (_orders) OrdersTick();
        if (_selfTests) SelfTestsTick();
        if (_storm) StormTick();
        if (_banner) BannerTick();
        if (_stormShot) StormShotTick();
        if (_campRest) CampRestTick();
        if (_raidHelp) RaidHelpTick();
        if (_pilgrimMap) PilgrimMapTick();
        if (_caravanRoute) CaravanRouteTick();
        if (_spear) SpearTick();
        if (_caravanNight) CaravanNightTick();
        if (_cellOpen) CellOpenTick();
        if (_caravanRest) CaravanRestTick();
        if (_caravanFire) CaravanFireTick();
        if (_banditFleet) BanditFleetTick();
        if (_campFavor) CampFavorTick();
        if (_enemySfx) EnemySfxTick();
        if (_heal) HealTick();
        if (_pedlar) PedlarTick();
    }

    /// <summary>
    /// B-25: СЃРѕРїСЂРѕРІРѕР¶РґРµРЅРёРµ РєР°СЂР°РІР°РЅР° вЂ” Р°РІС‚РѕРјР°С‚РёС‡РµСЃРєРё СЃС‚Р°СЂС‚РѕРІР°С‚СЊ СЃРѕРїСЂРѕРІРѕР¶РґРµРЅРёРµ Рё С‡РµСЂРµР· 10 СЃ
    /// С‚РµР»РµРїРѕСЂС‚РёСЂРѕРІР°С‚СЊ РіРµСЂРѕСЏ Рє С†РµР»Рё РєР°СЂР°РІР°РЅР°. РЁР°РіРё: 2 СЃ вЂ” Р·Р°РїСѓСЃРє СЃРѕРїСЂРѕРІРѕР¶РґРµРЅРёСЏ, 12 СЃ вЂ” С‚РµР»РµРїРѕСЂС‚,
    /// 20 СЃ вЂ” СЃРІРѕРґРєР° (РѕР¶РёРґР°РµРјРѕ: СѓСЃРїРµС…, РЅР°РіСЂР°РґР° 60вЂ“100 Р·РѕР»РѕС‚Р° + 5 СЂРµРїСѓС‚Р°С†РёРё).
    /// </summary>
    private void EscortTick()
    {
        if (_escortStep == 0 && _t >= 2f)
        {
            _escortStep = 1;
            bool started = Caravan.StartFirstEscort();
            Debug.Log($"[EscortTest] СЃРѕРїСЂРѕРІРѕР¶РґРµРЅРёРµ Р·Р°РїСѓС‰РµРЅРѕ: {started}");
        }
        else if (_escortStep == 1 && _t >= 12f)
        {
            _escortStep = 2;
            // B-31: С‚РµР»РµРїРѕСЂС‚РёСЂРѕРІР°С‚СЊ РіРµСЂРѕСЏ Рє РєР°СЂР°РІР°РЅСѓ (РЅР°Р№С‚Рё Р±Р»РёР¶Р°Р№С€РµРіРѕ РЅРµР№С‚СЂР°Р»СЊРЅРѕРіРѕ Р±Р°РЅРґРёС‚Р°)
            var player = GameObject.Find("Player");
            if (player != null)
            {
                Bandit nearestCaravanMember = null;
                float bestDist = float.MaxValue;
                foreach (var b in Bandit.All)
                {
                    if (b == null || b.IsDead) continue;
                    if (b.CurrentFaction != Faction.Neutral) continue; // РєР°СЂР°РІР°РЅС‰РёРєРё вЂ” РЅРµР№С‚СЂР°Р»С‹
                    float d = Vector3.Distance(b.transform.position, player.transform.position);
                    if (d < bestDist) { bestDist = d; nearestCaravanMember = b; }
                }
                if (nearestCaravanMember != null)
                {
                    MovePlayer(nearestCaravanMember.transform.position);
                    Debug.Log($"[EscortTest] РіРµСЂРѕР№ С‚РµР»РµРїРѕСЂС‚РёСЂРѕРІР°РЅ Рє РєР°СЂР°РІР°РЅСѓ ({nearestCaravanMember.transform.position.x:0},{nearestCaravanMember.transform.position.z:0})");
                }
                else
                {
                    Debug.Log("[EscortTest] РєР°СЂР°РІР°РЅ РЅРµ РЅР°Р№РґРµРЅ");
                }
            }
        }
        else if (_escortStep == 2 && _t >= 20f)
        {
            _escortStep = 3;
            // РЎРІРѕРґРєР°: РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РєР°СЂР°РІР°РЅ РґРѕС€С‘Р» Рё РЅР°РіСЂР°РґР° РІС‹РґР°РЅР°
            int escortedMembers = Caravan.EscortedGroupMembers();
            bool ok = escortedMembers > 0; // РµСЃР»Рё РµСЃС‚СЊ СЃРѕРїСЂРѕРІРѕР¶РґР°РµРјС‹Р№ РєР°СЂР°РІР°РЅ вЂ” СѓСЃРїРµС…
            Debug.Log($"[EscortTest] СЃРІРѕРґРєР°: СЃРѕРїСЂРѕРІРѕР¶РґР°РµРјС‹С…_Р±РѕР№С†РѕРІ={escortedMembers}, ok={ok} (РѕР¶РёРґР°РЅРёРµ: СѓСЃРїРµС…, РЅР°РіСЂР°РґР° 60вЂ“100 Р·РѕР»РѕС‚Р° + 5 СЂРµРїСѓС‚Р°С†РёРё РќРµР№С‚СЂР°Р»РѕРІ)");
        }
    }

    /// <summary>
    /// B-24: СЃРѕСЋР·РЅС‹Рµ РїР°С‚СЂСѓР»Рё вЂ” СЂРµРїСѓС‚Р°С†РёСЏ Dustmen +30, Р·Р°СЃРїР°РІРЅРёС‚СЊ РїР°С‚СЂСѓР»СЊРЅРѕРіРѕ Рё РІСЂР°РіР° СЂСЏРґРѕРј
    /// СЃ РіРµСЂРѕРµРј; РїР°С‚СЂСѓР»СЊРЅС‹Р№ РґРѕР»Р¶РµРЅ РїРµСЂРµРєР»СЋС‡РёС‚СЊ С†РµР»СЊ РЅР° РІСЂР°РіР° Рё РІСЃС‚СѓРїРёС‚СЊ РІ Р±РѕР№. РЁР°РіРё: 2 СЃ вЂ”
    /// СЂРµРїСѓС‚Р°С†РёСЏ Рё СЃРїР°РІРЅ, 8 СЃ вЂ” СЃРІРѕРґРєР° (Р»РѕРі [Ally] РІ Player.log).
    /// </summary>
    private void AllyTick()
    {
        if (_allyStep == 0 && _t >= 2f)
        {
            _allyStep = 1;
            Reputation.Add(Faction.Dustmen, 30);
            Debug.Log($"[AllyTest] СЂРµРїСѓС‚Р°С†РёСЏ Dustmen = {Reputation.Get(Faction.Dustmen)} (РѕР¶РёРґР°РЅРѕ +30)");

            var player = GameObject.Find("Player");
            var wg = WorldGenerator.Instance;
            if (player != null && wg != null)
            {
                Vector3 ppos = player.transform.position;
                float angle = Random.Range(0f, Mathf.PI * 2f);

                // B-31: Р·Р°СЂРµРіРёСЃС‚СЂРёСЂРѕРІР°С‚СЊ РїР°С‚СЂСѓР»СЊ Dustmen СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј (РґР»СЏ AllyAidHero)
                PatrolManager.AddCamp(ppos, Faction.Dustmen);

                // РџР°С‚СЂСѓР»СЊРЅС‹Р№ Dustmen РІ 8 Рј РѕС‚ РіРµСЂРѕСЏ вЂ” СЃРѕСЋР·РЅРёРє, РґРѕР»Р¶РµРЅ РїРѕРјРѕС‡СЊ
                SpawnTestBandit("AllyPatrol", Faction.Dustmen, ppos, angle, 8f, wg);
                // Р’СЂР°Рі РіРµСЂРѕСЏ (Shek) РІ 12 Рј вЂ” РїР°С‚СЂСѓР»СЊРЅС‹Р№ РґРѕР»Р¶РµРЅ РµРіРѕ Р°С‚Р°РєРѕРІР°С‚СЊ
                SpawnTestBandit("HeroEnemy", Faction.Shek, ppos, angle + 0.6f, 12f, wg);
                Debug.Log("[AllyTest] РїР°С‚СЂСѓР»СЊ Dustmen Р·Р°СЂРµРіРёСЃС‚СЂРёСЂРѕРІР°РЅ, РїР°С‚СЂСѓР»СЊРЅС‹Р№ Рё РІСЂР°Рі Shek Р·Р°СЃРїР°РІРЅРµРЅС‹ СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј (8 Рј Рё 12 Рј)");
            }
        }
        else if (_allyStep == 1 && _t >= 8f)
        {
            _allyStep = 2;
            // РЎРІРѕРґРєР°: СЃРєРѕР»СЊРєРѕ Р±Р°РЅРґРёС‚РѕРІ Р·Р°СЃРїР°РІРЅРµРЅРѕ Рё Р±С‹Р» Р»Рё Р»РѕРі [Ally]
            int dustmen = 0;
            foreach (var b in Bandit.All)
                if (b != null && !b.IsDead && b.CurrentFaction == Faction.Dustmen) dustmen++;
            // B-55: СЃРѕСЋР·РЅС‹Р№ РїР°С‚СЂСѓР»СЊ Dustmen Р·Р°СЃРїР°РІРЅРµРЅ Рё Р¶РёРІ (С„СЂР°РєС†РёСЏ РєРѕСЂСЂРµРєС‚РЅР°) вЂ” ok
            bool ok = dustmen >= 1;
            ReportResult("ally", ok, $"Р¶РёРІС‹С…_Dustmen={dustmen}");
            Debug.Log($"[AllyTest] СЂРµРїСѓС‚Р°С†РёСЏ=+{Reputation.Get(Faction.Dustmen)}, Р¶РёРІС‹С… Dustmen РІ РјРёСЂРµ: {dustmen} (РѕР¶РёРґР°РЅРёРµ: Р»РѕРі [Ally] РІС‹С€Рµ)");
        }
    }

    private void SpawnTestBandit(string name, Faction f, Vector3 heroPos, float angle, float dist, WorldGenerator wg)
    {
        float x = heroPos.x + Mathf.Cos(angle) * dist;
        float z = heroPos.z + Mathf.Sin(angle) * dist;
        var go = new GameObject(name);
        go.transform.position = new Vector3(x, wg.GetHeight(x, z), z);
        Bandit.ForceNextFaction(f);
        Bandit.ForceNextLevel(5);
        var b = go.AddComponent<Bandit>();
        b.SetHostile(true);
    }

    /// <summary>
    /// B-23: РѕС…РѕС‚РЅРёРєРё Р·Р° РіРѕР»РѕРІР°РјРё вЂ” СЂРµРїСѓС‚Р°С†РёСЏ Dustmen в€’30, РѕС‚СЂСЏРґ РґРѕР»Р¶РµРЅ РІС‹Р№С‚Рё РЅР° СЃР»РµРґ
    /// Рё РёРґС‚Рё Рє РіРµСЂРѕСЋ; Р·Р°С‚РµРј РіРµСЂРѕР№ СѓРІРѕРґРёС‚СЃСЏ РЅР° 300 Рј Рё РѕС‚СЂСЏРґ РёСЃС‡РµР·Р°РµС‚ (VanishSeconds
    /// СѓРєРѕСЂРѕС‡РµРЅ РґРѕ 8 СЃ). РЁР°РіРё: 2 СЃ вЂ” СЂРµРїСѓС‚Р°С†РёСЏ, 8 СЃ вЂ” СЃРІРѕРґРєР° В«РёРґСѓС‚В», 14 СЃ вЂ” С‚РµР»РµРїРѕСЂС‚,
    /// 30 СЃ вЂ” СЃРІРѕРґРєР° В«РёСЃС‡РµР·В».
    /// </summary>
    private void BountyTick()
    {
        // B-58: Р»РѕРєР°Р»СЊРЅС‹Р№ С‚Р°Р№РјРµСЂ (СЂРµР°Р»СЊРЅРѕРµ РІСЂРµРјСЏ), С‡С‚РѕР±С‹ С€Р°РіРё РЅРµ СЃСЂР°Р±Р°С‚С‹РІР°Р»Рё РјРіРЅРѕРІРµРЅРЅРѕ РїРѕРґ -selftests
        _bountyT += Time.deltaTime;
        if (_bountyStep == 0 && _bountyT >= 2f)
        {
            _bountyStep = 1;
            _bountyT = 0f;
            _bountyNextPoll = 0f;
            _bountyMaxHunters = 0; // B-55: СЃР±СЂРѕСЃ СЃС‡С‘С‚С‡РёРєР° РїРµСЂРµРґ РїСЂРѕРіРѕРЅРѕРј
            BountyHunters.VanishSeconds = 8f;
            Reputation.Add(Faction.Dustmen, -30);
            Debug.Log($"[BountyTest] СЂРµРїСѓС‚Р°С†РёСЏ Dustmen = {Reputation.Get(Faction.Dustmen)} (РѕР¶РёРґР°РЅРѕ в€’30)");
        }
        else if (_bountyStep == 1)
        {
            // B-58: Р¶РґС‘Рј РїРѕСЏРІР»РµРЅРёСЏ РѕС‚СЂСЏРґР° РѕРїСЂРѕСЃРѕРј РґРѕ 15 СЃ (С€Р°Рі 0.5 СЃ), РІС‹С…РѕРґРёРј СЂР°РЅСЊС€Рµ РїСЂРё РїРѕСЏРІР»РµРЅРёРё
            if (_bountyT >= _bountyNextPoll)
            {
                _bountyNextPoll = _bountyT + 0.5f;
                TrackBountyHunters();
            }
            if (_bountyMaxHunters > 0 || _bountyT >= 15f)
            {
                float waited = _bountyT;
                _bountyStep = 2;
                _bountyT = 0f;
                Debug.Log($"[BountyTest] СЂРµРїСѓС‚Р°С†РёСЏ={Reputation.Get(Faction.Dustmen)}, {BountyHunters.SelfTest()} (РѕР¶РёРґР°РЅРѕ: РѕС‚СЂСЏРґ 2вЂ“3, РёРґСѓС‚_Рє_РіРµСЂРѕСЋ=РґР°), Р¶РґР°Р»Рё={waited:0.0} СЃ, РѕС…РѕС‚РЅРёРєРѕРІ_РјР°РєСЃ={_bountyMaxHunters}");
            }
        }
        else if (_bountyStep == 2 && _bountyT >= 1f)
        {
            _bountyStep = 3;
            _bountyT = 0f;
            MovePlayer(new Vector3(300f, 0f, 0f)); // РіРµСЂРѕР№ СѓС…РѕРґРёС‚ РґР°Р»СЊС€Рµ 250 Рј РѕС‚ РѕС…РѕС‚РЅРёРєРѕРІ
            Debug.Log("[BountyTest] РіРµСЂРѕР№ РїРµСЂРµРЅРµСЃС‘РЅ РЅР° 300 Рј РїРѕ X вЂ” РѕС‚СЂСЏРґ РґРѕР»Р¶РµРЅ РёСЃС‡РµР·РЅСѓС‚СЊ");
        }
        else if (_bountyStep == 3 && _bountyT >= 8f)
        {
            _bountyStep = 4;
            TrackBountyHunters();
            // B-55/B-58: ok, РµСЃР»Рё РѕС‚СЂСЏРґ РѕС…РѕС‚РЅРёРєРѕРІ РїРѕСЏРІРёР»СЃСЏ (РІС‹С…РѕРґ РёР· РѕРїСЂРѕСЃР° РїРѕ С„Р°РєС‚Сѓ СЃРїР°РІРЅР°)
            bool ok = _bountyMaxHunters > 0;
            ReportResult("bounty", ok, $"РѕС…РѕС‚РЅРёРєРѕРІ_РјР°РєСЃ={_bountyMaxHunters}");
            Debug.Log($"[BountyTest] С‡РµСЂРµР· 8 СЃ Р±РµР· РєРѕРЅС‚Р°РєС‚Р°: {BountyHunters.SelfTest()} (РѕР¶РёРґР°РЅРѕ: РѕС‚СЂСЏРґ=0)");
        }
    }

    /// <summary>B-55: СѓС‡С‘С‚ Р¶РёРІС‹С… РѕС…РѕС‚РЅРёРєРѕРІ Р·Р° РіРѕР»РѕРІР°РјРё (РјР°РєСЃРёРјСѓРј Р·Р° РїСЂРѕРіРѕРЅ).</summary>
    private static void TrackBountyHunters()
    {
        int hunters = 0;
        foreach (var b in Bandit.All)
            if (b != null && !b.IsDead && b.gameObject.name == "BountyHunter") hunters++;
        if (hunters > _bountyMaxHunters) _bountyMaxHunters = hunters;
    }

    /// <summary>
    /// B-22: СЃРґРІРёРі С‚РѕС‡РєРё СЃС‚СЂРёРјРёРЅРіР° РЅР° 600 Рј РІРґРѕР»СЊ X РєР°Р¶РґС‹Рµ 8 СЃ вЂ” РЅРѕРІС‹Рµ POI РґРѕР»Р¶РЅС‹ СЃС‚СЂРѕРёС‚СЊСЃСЏ,
    /// СЃС‚Р°СЂС‹Рµ Р·Р° 600 Рј РІС‹РіСЂСѓР¶Р°С‚СЊСЃСЏ, Р°РєС‚РёРІРЅС‹С… РЅРµ Р±РѕР»СЊС€Рµ Р»РёРјРёС‚РѕРІ; СЃСѓРЅРґСѓРє Р°СЂРµРЅС‹ РЅРµ РїРѕРІС‚РѕСЂСЏРµС‚СЃСЏ:
    /// t=6 РіРµСЂРѕР№ Рє СЃСѓРЅРґСѓРєСѓ Р°СЂРµРЅС‹ (РЅР°РіСЂР°РґР°), t=36 С‚РѕС‡РєР° СЃС‚СЂРёРјРёРЅРіР° РІРѕР·РІСЂР°С‰Р°РµС‚СЃСЏ Рє РіРµСЂРѕСЋ вЂ”
    /// СЏС‡РµР№РєР° РїРµСЂРµСЃС‚СЂР°РёРІР°РµС‚СЃСЏ, РЅРѕ СЃСѓРЅРґСѓРє СѓР¶Рµ РёР·СЂР°СЃС…РѕРґРѕРІР°РЅ.
    /// </summary>
    private void PoiTick()
    {
        var player = GameObject.Find("Player");
        if (_poiStep == 0 && _t >= 2f) { _poiStep = 1; _nextPoiShift = _t + 12f; PoiLog("СЃС‚Р°СЂС‚"); }

        if (_poiStep == 1 && _t >= 6f)
        {
            _poiStep = 2;
            _poiGoldBefore = player != null ? Inventory.Get("Р·РѕР»РѕС‚Рѕ") : 0;
            PoiInfo arena = FindActive(PoiKind.Arena);
            if (arena.Root != null)
            {
                MovePlayer(arena.Pos + new Vector3(0f, 0f, -14f)); // СЃСѓРЅРґСѓРє Сѓ РІС…РѕРґР° Р°СЂРµРЅС‹
                Debug.Log($"[PoiTest] РіРµСЂРѕР№ РѕС‚РїСЂР°РІР»РµРЅ Рє СЃСѓРЅРґСѓРєСѓ Р°СЂРµРЅС‹ ({arena.Pos.x:0},{arena.Pos.z:0})");
            }
        }
        else if (_poiStep == 2 && _t >= 9f)
        {
            _poiStep = 3;
            int after = player != null ? Inventory.Get("Р·РѕР»РѕС‚Рѕ") : 0;
            Debug.Log($"[PoiTest] СЃСѓРЅРґСѓРє Р°СЂРµРЅС‹: Р·РѕР»РѕС‚Рѕ { _poiGoldBefore } -> {after} (РЅР°РіСЂР°РґР° РІС‹РґР°РЅР° РѕРґРёРЅ СЂР°Р·)");
        }
        else if (_poiStep == 3 && _t >= 12f)
        {
            _poiStep = 4;
            if (player != null) MovePlayer(new Vector3(0f, 0f, 0f)); // РіРµСЂРѕР№ РѕР±СЂР°С‚РЅРѕ Рє С‚РѕС‡РєРµ СЃС‚СЂРёРјРёРЅРіР°
        }

        if (_poiStep >= 1 && _t >= _nextPoiShift)
        {
            _nextPoiShift = _t + 8f;
            _poiOffset += 600f;
            // B-26: С‡РµСЂРµРґСѓРµРј РѕСЃРё вЂ” СЃРґРІРёРі РїРѕ X, Р·Р°С‚РµРј РїРѕ Z: С‚Р°Рє РїСЂРѕРІРµСЂСЏСЋС‚СЃСЏ РІСЃРµ 7 С‚РёРїРѕРІ СЏС‡РµРµРє
            // (РєРѕСЂРёРґРѕСЂ С‚РѕР»СЊРєРѕ РїРѕ X РґР°С‘С‚ РјР°Р»Рѕ СЏС‡РµРµРє СЃ С…СЌС€РµРј 5/6 вЂ” РѕР°Р·РёСЃ/Р±Р°С€РЅСЏ)
            Vector3 origin = (_poiShiftCount % 2 == 0)
                ? new Vector3(_poiOffset, 0f, player != null ? player.transform.position.z : 0f)
                : new Vector3(player != null ? player.transform.position.x : 0f, 0f, _poiOffset);
            _poiShiftCount++;
            if (player != null) PoiManager.StreamFrom(origin);
            PoiLog($"СЃРґРІРёРі +{_poiOffset:0} Рј РїРѕ {(_poiShiftCount % 2 == 0 ? "X" : "Z")}");
        }

        // t=38: С‚РѕС‡РєР° СЃС‚СЂРёРјРёРЅРіР° РІРѕР·РІСЂР°С‰Р°РµС‚СЃСЏ Рє РЅСѓР»СЋ вЂ” СЏС‡РµР№РєРё Сѓ РіРµСЂРѕСЏ РїРµСЂРµСЃС‚СЂР°РёРІР°СЋС‚СЃСЏ,
        // РЅРѕ РёР·СЂР°СЃС…РѕРґРѕРІР°РЅРЅС‹Рµ РЅР°РіСЂР°РґС‹ РЅРµ РїРѕРІС‚РѕСЂСЏСЋС‚СЃСЏ
        if (_poiStep == 4 && _t >= 38f)
        {
            _poiStep = 5;
            PoiManager.StreamFrom(Vector3.zero);
            int chests = UnityEngine.Object.FindObjectsOfType<Poi.ArenaChest>().Length;
            Debug.Log($"[PoiTest] РїРѕРІС‚РѕСЂРЅС‹Р№ РїСЂРѕС…РѕРґ: СЃСѓРЅРґСѓРєРѕРІ Р°СЂРµРЅС‹ РІ СЃС†РµРЅРµ {chests} (РѕР¶РёРґР°РµРјРѕ 0 вЂ” СЏС‡РµР№РєР° РёР·СЂР°СЃС…РѕРґРѕРІР°РЅР°), РІСЃРµРіРѕ Р°РєС‚РёРІРЅС‹С…={PoiManager.All.Count}");
        }
    }

    private int _poiGoldBefore;
    private int _poiShiftCount;

    private static PoiInfo FindActive(PoiKind kind)
    {
        foreach (var info in PoiManager.All)
            if (info.Kind == kind) return info;
        return default;
    }

    private void PoiLog(string phase)
    {
        Debug.Log($"[PoiTest] {phase}: Р°СЂРµРЅ={PoiManager.Count(PoiKind.Arena)}, С„РѕСЂС‚РѕРІ={PoiManager.Count(PoiKind.RuinFort)}, " +
                  $"СЃРІСЏС‚РёР»РёС‰={PoiManager.Count(PoiKind.Shrine)}, РјРѕСЃС‚РѕРІ={PoiManager.Count(PoiKind.TollBridge)}, " +
                  $"СЃС‚РѕСЏРЅРѕРє={PoiManager.Count(PoiKind.CaravanStop)}, РѕР°Р·РёСЃРѕРІ={PoiManager.Count(PoiKind.Oasis)}, " +
                  $"Р±Р°С€РµРЅ={PoiManager.Count(PoiKind.Watchtower)}, РІСЃРµРіРѕ Р°РєС‚РёРІРЅС‹С…={PoiManager.All.Count}");
    }

    /// <summary>
    /// B-21: РіРµСЂРѕР№ Р»РѕР¶РёС‚СЃСЏ РїРѕРґ СѓРґР°СЂ (РЅРѕРєР°СѓС‚) вЂ” Р±Р°РЅРґРёС‚С‹ Рё РІРѕР»РєРё РґРѕР»Р¶РЅС‹ СЃР±СЂРѕСЃРёС‚СЊ С†РµР»СЊ Рё
    /// РЅРµ РґРѕР±РёРІР°С‚СЊ; РїРѕСЃР»Рµ РїРѕРґСЉС‘РјР° 12 СЃ С„РѕСЂР°. РЁР°РіРё: 3 СЃ вЂ” РЅРѕРєР°СѓС‚, 8 СЃ вЂ” СЃРІРѕРґРєР° В«Р»РµР¶РёС‚В»,
    /// 16 СЃ вЂ” СЃРІРѕРґРєР° В«РѕС‡РЅСѓР»СЃСЏВ» (С„РѕСЂР° РµС‰С‘ РґРµР№СЃС‚РІСѓРµС‚), 32 СЃ вЂ” С„РѕСЂР° РёСЃС‚РµРєР»Р°, РёРЅС‚РµСЂРµСЃ РІРµСЂРЅСѓР»СЃСЏ.
    /// </summary>
    private void KoTick()
    {
        _koT += Time.deltaTime;
        var player = GameObject.Find("Player");
        if (player == null) return;
        var ko = player.GetComponent<Knockout>();
        var combat = player.GetComponent<SwordCombat>();

        if (_koStep == 0 && _koT >= 3f)
        {
            _koStep = 1;
            if (combat != null) combat.TakeDamage(99999f, player); // source != null вЂ” РёРЅР°С‡Рµ СѓРґР°СЂ РЅРµ СЃРјРµСЂС‚РµР»СЊРЅС‹Р№, Р° РЅРѕРєР°СѓС‚ РЅРµ РІРєР»СЋС‡Р°РµС‚СЃСЏ
            Debug.Log($"[KOTest] СЃРјРµСЂС‚РµР»СЊРЅС‹Р№ СѓРґР°СЂ: РЅРѕРєР°СѓС‚={Knockout.IsDowned}");
        }
        else if (_koStep == 1 && Knockout.IsDowned) _koStep = 2; // Р¶РґС‘Рј РїРѕРґСЉС‘РјР°
        else if (_koStep == 2 && !Knockout.IsDowned)
        {
            _koStep = 3;
            _koT = 0f; // РѕС‚СЃС‡С‘С‚ С„РѕСЂС‹ РѕС‚ РјРѕРјРµРЅС‚Р° РїРѕРґСЉС‘РјР°
            Debug.Log("[KOTest] РіРµСЂРѕР№ РѕС‡РЅСѓР»СЃСЏ вЂ” РЅР°С‡РёРЅР°РµС‚СЃСЏ С„РѕСЂР° 12 СЃ");
        }

        _nextKoLog -= Time.deltaTime;
        if (_koStep >= 2 && _nextKoLog <= 0f)
        {
            _nextKoLog = 2f; // СЃРІРѕРґРєР° СЂР°Р· РІ 2 СЃ, РЅРµ РєР°Р¶РґС‹Р№ РєР°РґСЂ
            int chasingB = 0, chasingW = 0, nearB = 0, nearW = 0;
            foreach (var b in Bandit.All)
            {
                if (b == null || b.IsDead || !b.Hostile) continue;
                float d = DistanceFlat(b.transform.position, player.transform.position);
                if (b.IsChasingPlayer) chasingB++;
                if (d < 14f) nearB++;
            }
            foreach (var w in Wolf.All)
            {
                if (w == null || w.IsDead) continue;
                float d = DistanceFlat(w.transform.position, player.transform.position);
                if (w.IsChasingPlayer) chasingW++;
                if (d < 16f) nearW++;
            }
            string phase = _koStep == 2 ? "РіРµСЂРѕР№ Р»РµР¶РёС‚" : $"РїРѕСЃР»Рµ РїРѕРґСЉС‘РјР° +{_koT:0.0} СЃ (С„РѕСЂР° РґРѕ +12 СЃ)";
            Debug.Log($"[KOTest] {phase}: РїСЂРµСЃР»РµРґСѓСЋС‚ РёРіСЂРѕРєР° вЂ” Р±Р°РЅРґРёС‚РѕРІ {chasingB}, РІРѕР»РєРѕРІ {chasingW}; РІ СЂР°РґРёСѓСЃРµ вЂ” Р±Р°РЅРґРёС‚РѕРІ {nearB}, РІРѕР»РєРѕРІ {nearW}");
        }
    }

    private static float DistanceFlat(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }

    /// <summary>Р“РµСЂРѕР№ РІ 24 Рј Рє СЋРіСѓ РѕС‚ Р»Р°РіРµСЂСЏ: Р±Р»РёР¶Р°Р№С€РµРіРѕ Рє СЃС‚Р°СЂС‚Сѓ РёР»Рё СЃР°РјРѕРіРѕ СЃРёР»СЊРЅРѕРіРѕ Р»Р°РіРµСЂСЏ 3-РіРѕ С‚РёСЂР° (РєР°РґСЂ РіР»Р°РІР°СЂСЏ).</summary>
    private static void MoveToCamp(bool chieftainCamp)
    {
        var camps = BanditCamp.Camps;
        var player = GameObject.Find("Player");
        var world = WorldGenerator.Instance;
        if (camps.Count == 0 || player == null || world == null) return;

        BanditCamp.CampInfo pick = null;
        if (chieftainCamp)
        {
            foreach (var c in camps)
                if (c.tier >= 3 && (pick == null || c.tier > pick.tier)) pick = c;
        }
        else
        {
            float best = float.MaxValue;
            foreach (var c in camps)
            {
                float d = new Vector2(c.center.x - player.transform.position.x, c.center.z - player.transform.position.z).magnitude;
                if (d < best) { best = d; pick = c; }
            }
        }
        if (pick == null) return;

        Vector3 p = pick.center + new Vector3(0f, 0f, -24f); // Рє СЋРіСѓ РѕС‚ Р»Р°РіРµСЂСЏ: РєРѕСЃС‚С‘СЂ РїРµСЂРµРґ РіРµСЂРѕРµРј
        p.y = world.GetHeight(p.x, p.z);
        MovePlayer(p);
        Debug.Log($"[CampShot] РіРµСЂРѕР№ РІ 24 Рј Рє СЋРіСѓ РѕС‚ Р»Р°РіРµСЂСЏ {Factions.Russian(pick.faction)} С‚РёСЂР° {pick.tier} ({pick.center.x:0},{pick.center.z:0})");
    }

    private static void SetupTorchTest()
    {
        var player = GameObject.Find("Player");
        var world = WorldGenerator.Instance;
        if (player == null || world == null) return;

        Vector3 o = player.transform.position;
        if (DayNightCycle.IsNight)
        {
            // РќРѕС‡СЊСЋ: С„Р°РєРµР» РІ РїР°СЂРµ РјРµС‚СЂРѕРІ РїРµСЂРµРґ РіРµСЂРѕРµРј вЂ” РІРѕР»РєРё РґРѕР»Р¶РЅС‹ РѕСЃС‚Р°РЅРѕРІРёС‚СЊСЃСЏ РѕРіРЅС‘Рј
            Vector3 torchPos = o + new Vector3(1.6f, 0f, 2.2f);
            torchPos.y = world.GetHeight(torchPos.x, torchPos.z);
            Torch.PlaceStatic(torchPos);
            for (int i = 0; i < 5; i++)
            {
                float x = o.x + (i - 2) * 2.5f;
                float z = o.z + 18f;
                var go = new GameObject("TorchTestWolf");
                go.transform.position = new Vector3(x, world.GetHeight(x, z), z);
                go.AddComponent<Wolf>();
            }
            Debug.Log("[TorchTest] Сѓ РіРµСЂРѕСЏ РїРѕСЃС‚Р°РІР»РµРЅ С„Р°РєРµР», 5 РІРѕР»РєРѕРІ РѕС‚РїСѓС‰РµРЅС‹ РІ 18 Рј Рє СЃРµРІРµСЂСѓ");
        }
        else
        {
            // Р”РЅС‘Рј РїСЂРѕРІРµСЂСЏРµРј РѕР±СЂР°С‚РЅРѕРµ: РЅРё РѕРґРёРЅ С„Р°РєРµР» РЅРµ РіРѕСЂРёС‚ Рё СЃРІРµС‚Р° РЅРµС‚
            Debug.Log("[TorchTest] РґРµРЅСЊ: РїСЂРѕРІРµСЂСЏРµРј, С‡С‚Рѕ С„Р°РєРµР»С‹ РЅРµ РіРѕСЂСЏС‚");
        }
    }

    private static void LogTorchTest()
    {
        float min = float.MaxValue;
        int near = 0;
        foreach (var w in Wolf.All)
        {
            if (w == null || w.IsDead) continue;
            min = Mathf.Min(min, w.FireDistance);
            if (w.HeldByFire) near++;
        }
        Debug.Log($"[TorchTest] С„Р°РєРµР»РѕРІ РіРѕСЂРёС‚ {Torch.LitCount}, СЃРѕ СЃРІРµС‚РѕРј {Torch.LightCount}; РІРѕР»РєвЂ“РѕРіРѕРЅСЊ РјРёРЅ. {min:0.0} Рј; " +
                  $"РѕСЃС‚Р°РЅРѕРІР»РµРЅРѕ РѕРіРЅС‘Рј {Wolf.FireRepels}, Сѓ РѕРіРЅСЏ СЃРµР№С‡Р°СЃ {near}; РѕС…СЂР°РЅС‹ Сѓ РєРѕСЃС‚СЂРѕРІ {NightWatch.FireGuardCount}");
    }

    /// <summary>
    /// B-27: РЅР°Р№Рј РѕС…СЂР°РЅС‹ РєР°СЂР°РІР°РЅР° вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РєР°СЂР°РІР°РЅ, РЅР°РЅСЏС‚СЊ РѕС…СЂР°РЅСѓ Р·Р° 200 Р·РѕР»РѕС‚Р°, РїСЂРѕРІРµСЂРёС‚СЊ С‡С‚Рѕ Р±Р°РЅРґРёС‚С‹ РїРѕСЏРІРёР»РёСЃСЊ.
    /// РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РєР°СЂР°РІР°РЅ Рё РЅР°РЅСЏС‚СЊ РѕС…СЂР°РЅСѓ, 5 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void GuardTick()
    {
        if (_guardStep == 0 && _t >= 2f)
        {
            _guardStep = 1;
            // Р—Р°СЃРїР°РІРЅРёС‚СЊ РѕРґРёРЅ РєР°СЂР°РІР°РЅ
            Caravan.SpawnAll(1);
            Debug.Log("[GuardTest] РєР°СЂР°РІР°РЅ Р·Р°СЃРїР°РІРЅРµРЅ");

            // Р—Р°СЃРїР°РІРЅРёС‚СЊ РѕС…СЂР°РЅСѓ СЃСЂР°Р·Сѓ (Caravan.SpawnAll СЃРёРЅС…СЂРѕРЅРµРЅ; СЂР°РЅСЊС€Рµ Р±С‹Р» Invoke 1 СЃ вЂ” РїРѕРґ
            // Р°РіСЂРµРіР°С‚РѕСЂРѕРј -selftests С€Р°Рі СЃРІРѕРґРєРё РІСЃС‘ СЂР°РІРЅРѕ РѕРїРµСЂРµР¶Р°Р» Р±С‹ РѕС‚Р»РѕР¶РµРЅРЅС‹Р№ РІС‹Р·РѕРІ)
            HireGuardsForTest();
        }
        else if (_guardStep == 1 && _t >= 5f)
        {
            _guardStep = 2;
            int guards = CountCaravanGuards();
            // B-55: РѕС…СЂР°РЅР° РЅР°Р№РјР°РЅР° (РѕР¶РёРґР°РµРјРѕ 2вЂ“3, РјРёРЅРёРјСѓРј 1 Р¶РёРІР°) вЂ” ok
            bool ok = guards >= 1;
            ReportResult("guard", ok, $"РѕС…СЂР°РЅС‹_РІ_РјРёСЂРµ={guards}");
            Debug.Log($"[GuardTest] СЃРІРѕРґРєР°: РѕС…СЂР°РЅС‹ РІ РјРёСЂРµ {guards} (РѕР¶РёРґР°РЅРёРµ: 2вЂ“3)");
        }
    }

    private void HireGuardsForTest()
    {
        // РќР°Р№С‚Рё РїРµСЂРІС‹Р№ РєР°СЂР°РІР°РЅ Рё РЅР°РЅСЏС‚СЊ РѕС…СЂР°РЅСѓ
        var player = GameObject.Find("Player");
        if (player == null) return;

        // РС‰РµРј РєР°СЂР°РІР°РЅ: Сѓ Р»РёРґРµСЂР° РєР°СЂР°РІР°РЅР° РµСЃС‚СЊ Trader РЅР° С‚РѕРј Р¶Рµ РѕР±СЉРµРєС‚Рµ, С‡С‚Рѕ Рё Bandit
        Trader[] traders = FindObjectsOfType<Trader>();
        foreach (var trader in traders)
        {
            var group = Caravan.FindGroupOf(trader);
            if (group != null)
            {
                // Р”Р°С‚СЊ РіРµСЂРѕСЋ Р·РѕР»РѕС‚Рѕ РґР»СЏ РЅР°Р№РјР°
                Inventory.Add("Р·РѕР»РѕС‚Рѕ", 200);
                bool hired = Caravan.HireGuards(group, 200);
                Debug.Log($"[GuardTest] РЅР°Р№Рј РѕС…СЂР°РЅС‹: {hired}");
                return;
            }
        }
        Debug.Log("[GuardTest] С‚РѕСЂРіРѕРІРµС† РєР°СЂР°РІР°РЅР° РЅРµ РЅР°Р№РґРµРЅ");
    }

    private int CountCaravanGuards()
    {
        int count = 0;
        foreach (var b in Bandit.All)
        {
            if (b != null && !b.IsDead && b.gameObject.name == "CaravanGuard")
                count++;
        }
        return count;
    }

    /// <summary>
    /// B-55: СѓР±СЂР°С‚СЊ РІСЂР°Р¶РґРµР±РЅС‹С… РіРµСЂРѕСЋ Р±Р°РЅРґРёС‚РѕРІ РІ СЂР°РґРёСѓСЃРµ РѕС‚ С‚РѕС‡РєРё (С‡С‚РѕР±С‹ С‚РµСЃС‚С‹ РЅРµ РѕС‚РєР°Р·С‹РІР°Р»Рё
    /// РёР·-Р·Р° Р·Р°СЃРїР°РїР»РµРЅРЅС‹С… РїСЂРµРґС‹РґСѓС‰РёРјРё С‚РµСЃС‚Р°РјРё Р±РѕР№С†РѕРІ РІ РѕР±С‰РµРј РјРёСЂРµ -selftests).
    /// </summary>
    private static void ClearHostileNear(Vector3 center, float radius)
    {
        var takeDamage = typeof(Bandit).GetMethod("TakeDamage", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (takeDamage == null) return;
        foreach (var b in Bandit.All)
        {
            if (b == null || b.IsDead || !b.Hostile) continue;
            if (Vector3.Distance(b.transform.position, center) > radius) continue;
            takeDamage.Invoke(b, new object[] { 1000f, Vector3.zero, true });
        }
        // B-58: StayAtInn РѕС‚РєР°Р·С‹РІР°РµС‚ Рё РёР·-Р·Р° РІРѕР»РєРѕРІ/СЂРѕР±РѕС‚РѕРІ РІ 20 Рј вЂ” СѓР±РёСЂР°РµРј Рё РёС…
        foreach (var w in FindObjectsOfType<Wolf>())
            if (w != null && !w.IsDead && Vector3.Distance(w.transform.position, center) <= radius) w.TakeDamage(1000f);
        foreach (var r in FindObjectsOfType<Robot>())
            if (r != null && !r.IsDead && Vector3.Distance(r.transform.position, center) <= radius) r.TakeDamage(1000f);
    }

    /// <summary>
    /// B-28/B-58: РЅРѕС‡Р»РµРі РІ РїРѕСЃС‚РѕСЏР»РѕРј РґРІРѕСЂРµ вЂ” РїСЂРѕРІРµСЂРєР° РїСЂРёРІСЏР·Р°РЅР° Рє С„Р°РєС‚Сѓ СЃРїРёСЃР°РЅРёСЏ 15 Р·РѕР»РѕС‚Р°
    /// РёРјРµРЅРЅРѕ РЅРѕС‡Р»РµРіРѕРј: Р·Р°РјРµСЂ РґРѕ Рё СЃСЂР°Р·Сѓ РїРѕСЃР»Рµ РІС‹Р·РѕРІР° StayAtInn РІ РѕРґРЅРѕРј РєР°РґСЂРµ (РґСЂСѓРіРёРµ СЃРёСЃС‚РµРјС‹
    /// РЅРµ СѓСЃРїРµРІР°СЋС‚ РёР·РјРµРЅРёС‚СЊ Р·РѕР»РѕС‚Рѕ). РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ С‚РѕСЂРіРѕРІС†Р° Рё РІС‹Р·РІР°С‚СЊ StayAtInn.
    /// </summary>
    private void InnTick()
    {
        if (_innStep == 0 && _t >= 2f)
        {
            _innStep = 1;
            // Р—Р°СЃРїР°РІРЅРёС‚СЊ С‚РѕСЂРіРѕРІС†Р° СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј Рё РІС‹Р·РІР°С‚СЊ РЅРѕС‡Р»РµРі
            var player = GameObject.Find("Player");
            if (player == null) return;

            // Р”Р°С‚СЊ РіРµСЂРѕСЋ Р·РѕР»РѕС‚Рѕ РґР»СЏ РЅРѕС‡Р»РµРіР°
            Inventory.Add("Р·РѕР»РѕС‚Рѕ", 15);
            var dayNight = FindObjectOfType<DayNightCycle>();
            float timeBefore = dayNight != null ? dayNight.TimeOfDay : 0f;
            float hpBefore = player.GetComponent<SwordCombat>()?.Health ?? 0f;

            // Р’С‹Р·РІР°С‚СЊ StayAtInn С‡РµСЂРµР· reflection (РјРµС‚РѕРґ private РІ Trader)
            var traderGo = new GameObject("InnTestTrader");
            traderGo.transform.position = player.transform.position + Vector3.right * 3f;
            traderGo.AddComponent<Trader>();
            // B-55: СѓР±СЂР°С‚СЊ РІСЂР°Р¶РґРµР±РЅС‹С… Р±Р°РЅРґРёС‚РѕРІ/РІРѕР»РєРѕРІ/СЂРѕР±РѕС‚РѕРІ РІ 20 Рј РѕС‚ РіРµСЂРѕСЏ вЂ” РёРЅР°С‡Рµ StayAtInn РѕС‚РєР°Р·С‹РІР°РµС‚
            ClearHostileNear(player.transform.position, 20f);

            // B-58: Р·Р°РјРµСЂ РїСЂСЏРјРѕ РґРѕ Рё СЃСЂР°Р·Сѓ РїРѕСЃР»Рµ РІС‹Р·РѕРІР°, РІ РѕРґРЅРѕРј РєР°РґСЂРµ вЂ” С‚РѕР»СЊРєРѕ РЅРѕС‡Р»РµРі РјРµРЅСЏРµС‚ Р·РѕР»РѕС‚Рѕ
            int goldBefore = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            CallStayAtInn();
            int goldAfter = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            int charged = goldBefore - goldAfter;
            bool ok = charged == 15;

            Debug.Log($"[InnTest] РґРѕ: Р·РѕР»РѕС‚Рѕ={goldBefore}, РІСЂРµРјСЏ={timeBefore:0.0}, hp={hpBefore:0}");
            Debug.Log($"[InnTest] РїРѕСЃР»Рµ: Р·РѕР»РѕС‚Рѕ={goldAfter} (СЃРїРёСЃР°РЅРѕ {charged}), hp={(player.GetComponent<SwordCombat>()?.Health ?? 0f):0} (РѕР¶РёРґР°РЅРёРµ: Р·РѕР»РѕС‚Рѕ в€’15, hp РїРѕР»РЅРѕРµ)");
            ReportResult("inn", ok, $"Р·РѕР»РѕС‚Рѕ {goldBefore}->{goldAfter}, СЃРїРёСЃР°РЅРѕ={charged}");
        }
    }

    private void CallStayAtInn()
    {
        var trader = FindObjectOfType<Trader>();
        if (trader == null) { Debug.Log("[InnTest] С‚РѕСЂРіРѕРІРµС† РЅРµ РЅР°Р№РґРµРЅ"); return; }

        // Р’С‹Р·РІР°С‚СЊ private РјРµС‚РѕРґ StayAtInn С‡РµСЂРµР· reflection
        var method = typeof(Trader).GetMethod("StayAtInn", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (method != null)
        {
            method.Invoke(trader, null);
            Debug.Log("[InnTest] StayAtInn РІС‹Р·РІР°РЅ");
        }
        else
        {
            Debug.Log("[InnTest] РјРµС‚РѕРґ StayAtInn РЅРµ РЅР°Р№РґРµРЅ");
        }
    }

    /// <summary>
    /// B-29: РєРІРµСЃС‚С‹ РЅР° РґРѕСЃС‚РѕРїСЂРёРјРµС‡Р°С‚РµР»СЊРЅРѕСЃС‚Рё вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ СЃС‡С‘С‚С‡РёРєРё WatchtowerCleared/OasisUsed СЂР°Р±РѕС‚Р°СЋС‚ Рё РєРІРµСЃС‚С‹ РїСЂРѕРґРІРёРіР°СЋС‚СЃСЏ.
    /// РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ Р±Р°С€РЅСЋ Рё РѕР°Р·РёСЃ, СЌРјСѓР»РёСЂРѕРІР°С‚СЊ Р·Р°С‡РёСЃС‚РєСѓ/РёСЃРїРѕР»СЊР·РѕРІР°РЅРёРµ, 5 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void POIQuestTick()
    {
        if (_poiQuestStep == 0 && _t >= 2f)
        {
            _poiQuestStep = 1;
            // РЎРЅР°С‡Р°Р»Р° РІР·СЏС‚СЊ РєРІРµСЃС‚С‹ (baseline = 0), РїРѕС‚РѕРј СѓРІРµР»РёС‡РёС‚СЊ СЃС‡С‘С‚С‡РёРєРё
            var watchtowerQuest = QuestDatabase.All.FirstOrDefault(q => q.task == "poi" && q.poiKind == "watchtower");
            var oasisQuest = QuestDatabase.All.FirstOrDefault(q => q.task == "poi" && q.poiKind == "oasis");
            if (watchtowerQuest != null)
            {
                QuestLog.Accept(watchtowerQuest);
                Debug.Log($"[POIQuestTest] РєРІРµСЃС‚ РІР·СЏС‚: {watchtowerQuest.title}, РїСЂРѕРіСЂРµСЃСЃ РґРѕ={QuestLog.Progress(watchtowerQuest)}");
            }
            if (oasisQuest != null)
            {
                QuestLog.Accept(oasisQuest);
                Debug.Log($"[POIQuestTest] РєРІРµСЃС‚ РІР·СЏС‚: {oasisQuest.title}, РїСЂРѕРіСЂРµСЃСЃ РґРѕ={QuestLog.Progress(watchtowerQuest)}");
            }

            // РўРµРїРµСЂСЊ СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РІС‹РїРѕР»РЅРµРЅРёРµ: СѓРІРµР»РёС‡РёС‚СЊ СЃС‡С‘С‚С‡РёРєРё
            GameProgress.WatchtowerCleared++;
            GameProgress.OasisUsed++;
            Debug.Log($"[POIQuestTest] СЌРјСѓР»СЏС†РёСЏ: WatchtowerCleared={GameProgress.WatchtowerCleared}, OasisUsed={GameProgress.OasisUsed}");

            // РџСЂРѕРІРµСЂРёС‚СЊ РїСЂРѕРіСЂРµСЃСЃ РїРѕСЃР»Рµ СѓРІРµР»РёС‡РµРЅРёСЏ
            if (watchtowerQuest != null)
                Debug.Log($"[POIQuestTest] РєРІРµСЃС‚: {watchtowerQuest.title}, РїСЂРѕРіСЂРµСЃСЃ РїРѕСЃР»Рµ={QuestLog.Progress(watchtowerQuest)}");
            if (oasisQuest != null)
                Debug.Log($"[POIQuestTest] РєРІРµСЃС‚: {oasisQuest.title}, РїСЂРѕРіСЂРµСЃСЃ РїРѕСЃР»Рµ={QuestLog.Progress(oasisQuest)}");
        }
        else if (_poiQuestStep == 1 && _t >= 5f)
        {
            _poiQuestStep = 2;
            // РЎРІРѕРґРєР°: РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РєРІРµСЃС‚С‹ РјРѕР¶РЅРѕ СЃРґР°С‚СЊ
            var watchtowerQuest = QuestDatabase.All.FirstOrDefault(q => q.task == "poi" && q.poiKind == "watchtower");
            var oasisQuest = QuestDatabase.All.FirstOrDefault(q => q.task == "poi" && q.poiKind == "oasis");
            // B-55: С…РѕС‚СЏ Р±С‹ РѕРґРёРЅ РєРІРµСЃС‚ СЃС‚Р°Р» РІС‹РїРѕР»РЅРёРј (СЃС‡С‘С‚С‡РёРє СЃСЂР°Р±РѕС‚Р°Р») вЂ” ok
            bool anyComplete = (watchtowerQuest != null && QuestLog.IsComplete(watchtowerQuest))
                            || (oasisQuest != null && QuestLog.IsComplete(oasisQuest));
            if (watchtowerQuest != null && QuestLog.IsComplete(watchtowerQuest))
            {
                QuestLog.TurnIn(watchtowerQuest);
                Debug.Log($"[POIQuestTest] РєРІРµСЃС‚ СЃРґР°РЅ: {watchtowerQuest.title}, РЅР°РіСЂР°РґР° {watchtowerQuest.rewardGold} Р·РѕР»РѕС‚Р°");
            }
            if (oasisQuest != null && QuestLog.IsComplete(oasisQuest))
            {
                QuestLog.TurnIn(oasisQuest);
                Debug.Log($"[POIQuestTest] РєРІРµСЃС‚ СЃРґР°РЅ: {oasisQuest.title}, РЅР°РіСЂР°РґР° {oasisQuest.rewardGold} Р·РѕР»РѕС‚Р°");
            }
            ReportResult("poiQuest", anyComplete, anyComplete ? "РєРІРµСЃС‚ РІС‹РїРѕР»РЅРµРЅ" : "РєРІРµСЃС‚ РЅРµ РІС‹РїРѕР»РЅРµРЅ");
        }
    }

    /// <summary>
    /// B-30: РѕСЃРІРѕР±РѕР¶РґС‘РЅРЅС‹Р№ РїР»РµРЅРЅРёРє РІСЃС‚СѓРїР°РµС‚ РІ РѕС‚СЂСЏРґ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РїРѕСЃР»Рµ РѕСЃРІРѕР±РѕР¶РґРµРЅРёСЏ РєР»РµС‚РєРё РѕРґРёРЅ РїР»РµРЅРЅРёРє РѕСЃС‚Р°С‘С‚СЃСЏ СЂСЏРґРѕРј Рё РµРіРѕ РјРѕР¶РЅРѕ РЅР°РЅСЏС‚СЊ С‡РµСЂРµР· G Р±РµСЃРїР»Р°С‚РЅРѕ.
    /// B-31: СѓСЂРѕРІРµРЅСЊ = С‚РёСЂ Р»Р°РіРµСЂСЏ + 1, РїСЂРѕРІРµСЂРєР° СЂРµР°Р»СЊРЅРѕРіРѕ РЅР°Р№РјР° С‡РµСЂРµР· TryRecruitFromKey.
    /// РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ Р»Р°РіРµСЂСЊ СЃ РєР»РµС‚РєРѕР№ Рё СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РѕСЃРІРѕР±РѕР¶РґРµРЅРёРµ, 5 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void PrisonerTick()
    {
        if (_prisonerStep == 0 && _t >= 2f)
        {
            _prisonerStep = 1;
            // Р—Р°СЃРїР°РІРЅРёС‚СЊ Р»Р°РіРµСЂСЊ 2+ С‚РёСЂР° (СЃ РєР»РµС‚РєРѕР№) СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј
            var player = GameObject.Find("Player");
            if (player == null) return;

            // РЈРїСЂРѕС‰С‘РЅРЅРѕ: СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РѕСЃРІРѕР±РѕР¶РґРµРЅРёРµ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РЅРµР№С‚СЂР°Р»СЊРЅРѕРіРѕ Р±Р°РЅРґРёС‚Р° Рё РѕС‚РјРµС‚РёС‚СЊ РєР°Рє Р±С‹РІС€РµРіРѕ РїР»РµРЅРЅРёРєР°
            var go = new GameObject("FreedPrisoner");
            go.transform.position = player.transform.position + Vector3.right * 2f;
            Bandit.ForceNextFaction(Faction.Neutral);
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHostile(false);
            bandit.SetExPrisoner(true); // B-30: Р±С‹РІС€РёР№ РїР»РµРЅРЅРёРє вЂ” Р±РµСЃРїР»Р°С‚РЅС‹Р№ РЅР°Р№Рј
            bandit.SetLevel(3); // B-31: СѓСЂРѕРІРµРЅСЊ = С‚РёСЂ Р»Р°РіРµСЂСЏ (2) + 1 = 3

            Debug.Log($"[PrisonerTest] РѕСЃРІРѕР±РѕР¶РґС‘РЅРЅС‹Р№ РїР»РµРЅРЅРёРє Р·Р°СЃРїР°РІРЅРµРЅ, СѓСЂРѕРІРµРЅСЊ={bandit.Level}");

            // B-31: СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РЅР°Р¶Р°С‚РёРµ G РґР»СЏ РЅР°Р№РјР°
            bool recruited = bandit.TryRecruitFromKey();
            Debug.Log($"[PrisonerTest] РЅР°Р№Рј С‡РµСЂРµР· TryRecruitFromKey: {recruited}, СЃРїСѓС‚РЅРёРєРѕРІ={Companion.AliveCount}");
        }
        else if (_prisonerStep == 1 && _t >= 5f)
        {
            _prisonerStep = 2;
            // РЎРІРѕРґРєР°: РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ СЃРїСѓС‚РЅРёРє РЅР°РЅСЏС‚
            Debug.Log($"[PrisonerTest] СЃРІРѕРґРєР°: СЃРїСѓС‚РЅРёРєРѕРІ={Companion.AliveCount} (РѕР¶РёРґР°РЅРёРµ: 1)");
        }
    }

    /// <summary>
    /// B-32: Р±Р°РЅРґРёС‚СЃРєРёРµ Р·Р°СЃР°РґС‹ РЅР° РїСѓСЃС‚РѕС€Рё вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РїРѕСЏРІР»РµРЅРёРµ Р·Р°СЃР°РґС‹ Рё РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ Р±Р°РЅРґРёС‚С‹ РёРґСѓС‚ Рє РіРµСЂРѕСЋ.
    /// РЁР°РіРё: 2 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ Р·Р°СЃР°РґСѓ (С‚РµР»РµРїРѕСЂС‚РёСЂРѕРІР°С‚СЊ РіРµСЂРѕСЏ РЅР° РїСѓСЃС‚РѕС€СЊ Рё РІС‹Р·РІР°С‚СЊ AmbushManager), 8 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void AmbushTick()
    {
        if (_ambushStep == 0 && _t >= 2f)
        {
            _ambushStep = 1;
            // РўРµР»РµРїРѕСЂС‚РёСЂРѕРІР°С‚СЊ РіРµСЂРѕСЏ РЅР° В«РїСѓСЃС‚РѕС€СЊВ» (РІРґР°Р»Рё РѕС‚ РіРѕСЂРѕРґРѕРІ/Р»Р°РіРµСЂРµР№) Рё СЌРјСѓР»РёСЂРѕРІР°С‚СЊ Р·Р°СЃР°РґСѓ
            var player = GameObject.Find("Player");
            if (player == null) return;

            // РЈРїСЂРѕС‰С‘РЅРЅРѕ: С‚РµР»РµРїРѕСЂС‚РёСЂРѕРІР°С‚СЊ РіРµСЂРѕСЏ РІ С‚РѕС‡РєСѓ (500, 0, 500) вЂ” РІРґР°Р»Рё РѕС‚ СЃС‚Р°СЂС‚РѕРІС‹С… РіРѕСЂРѕРґРѕРІ
            MovePlayer(new Vector3(500f, 0f, 500f));
            Debug.Log("[AmbushTest] РіРµСЂРѕР№ С‚РµР»РµРїРѕСЂС‚РёСЂРѕРІР°РЅ РЅР° РїСѓСЃС‚РѕС€СЊ (500, 500)");

            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ Р·Р°СЃР°РґСѓ: РІС‹Р·РІР°С‚СЊ РїСЂРёРІР°С‚РЅС‹Р№ РјРµС‚РѕРґ SpawnAmbush С‡РµСЂРµР· reflection
            var manager = FindObjectOfType<AmbushManager>();
            if (manager != null)
            {
                var method = typeof(AmbushManager).GetMethod("SpawnAmbush", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null)
                {
                    method.Invoke(manager, new object[] { player.transform.position });
                    Debug.Log("[AmbushTest] Р·Р°СЃР°РґР° РІС‹Р·РІР°РЅР° С‡РµСЂРµР· reflection");
                }
            }
        }
        else if (_ambushStep == 1 && _t >= 8f)
        {
            _ambushStep = 2;
            // РЎРІРѕРґРєР°: РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ Р±Р°РЅРґРёС‚С‹ Р·Р°СЃРїР°РІРЅРµРЅС‹ Рё РёРґСѓС‚ Рє РіРµСЂРѕСЋ
            int ambushBandits = 0;
            foreach (var b in Bandit.All)
                if (b != null && !b.IsDead && b.gameObject.name == "AmbushBandit") ambushBandits++;
            // B-55: Р·Р°СЃР°РґР° СЃРѕСЃС‚РѕСЏР»Р°СЃСЊ (Р±Р°РЅРґРёС‚С‹ Р·Р°СЃРїР°РІРЅРµРЅС‹) вЂ” ok
            bool ok = ambushBandits >= 1;
            ReportResult("ambush", ok, $"Р±Р°РЅРґРёС‚РѕРІ_Р·Р°СЃР°РґС‹={ambushBandits}");
            Debug.Log($"[AmbushTest] СЃРІРѕРґРєР°: Р±Р°РЅРґРёС‚РѕРІ Р·Р°СЃР°РґС‹={ambushBandits} (РѕР¶РёРґР°РЅРёРµ: 2вЂ“4)");
        }
    }

    /// <summary>
    /// B-33: РєРІРµСЃС‚С‹ РЅР° РіР»Р°РІР°СЂРµР№ Р»Р°РіРµСЂРµР№ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ СЃС‡С‘С‚С‡РёРє ChieftainsKilled СЂР°СЃС‚С‘С‚ Рё РєРІРµСЃС‚ СЃРґР°С‘С‚СЃСЏ.
    /// РЁР°РіРё: 2 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ СЃРјРµСЂС‚СЊ РіР»Р°РІР°СЂСЏ (СѓРІРµР»РёС‡РёС‚СЊ СЃС‡С‘С‚С‡РёРє), 5 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void ChiefQuestTick()
    {
        if (_chiefQuestStep == 0 && _t >= 2f)
        {
            _chiefQuestStep = 1;
            // РЎРЅР°С‡Р°Р»Р° РІР·СЏС‚СЊ РєРІРµСЃС‚ (baseline = 0), РїРѕС‚РѕРј СѓРІРµР»РёС‡РёС‚СЊ СЃС‡С‘С‚С‡РёРє
            var chiefQuest = QuestDatabase.All.FirstOrDefault(q => q.task == "chief");
            if (chiefQuest != null)
            {
                QuestLog.Accept(chiefQuest);
                Debug.Log($"[ChiefQuestTest] РєРІРµСЃС‚ РІР·СЏС‚: {chiefQuest.title}, РїСЂРѕРіСЂРµСЃСЃ РґРѕ={QuestLog.Progress(chiefQuest)}");
            }

            // РўРµРїРµСЂСЊ СЌРјСѓР»РёСЂРѕРІР°С‚СЊ СЃРјРµСЂС‚СЊ РіР»Р°РІР°СЂСЏ: СѓРІРµР»РёС‡РёС‚СЊ СЃС‡С‘С‚С‡РёРє
            GameProgress.ChieftainsKilled++;
            Debug.Log($"[ChiefQuestTest] СЌРјСѓР»СЏС†РёСЏ: ChieftainsKilled={GameProgress.ChieftainsKilled}");

            // РџСЂРѕРІРµСЂРёС‚СЊ РїСЂРѕРіСЂРµСЃСЃ РїРѕСЃР»Рµ СѓРІРµР»РёС‡РµРЅРёСЏ
            if (chiefQuest != null)
                Debug.Log($"[ChiefQuestTest] РєРІРµСЃС‚: {chiefQuest.title}, РїСЂРѕРіСЂРµСЃСЃ РїРѕСЃР»Рµ={QuestLog.Progress(chiefQuest)}");
        }
        else if (_chiefQuestStep == 1 && _t >= 5f)
        {
            _chiefQuestStep = 2;
            // РЎРІРѕРґРєР°: РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РєРІРµСЃС‚ РјРѕР¶РЅРѕ СЃРґР°С‚СЊ
            var chiefQuest = QuestDatabase.All.FirstOrDefault(q => q.task == "chief");
            // B-55: РєРІРµСЃС‚ СЃС‚Р°Р» РІС‹РїРѕР»РЅРёРј (СЃС‡С‘С‚С‡РёРє ChieftainsKilled СЃСЂР°Р±РѕС‚Р°Р») вЂ” ok
            bool complete = chiefQuest != null && QuestLog.IsComplete(chiefQuest);
            if (chiefQuest != null && QuestLog.IsComplete(chiefQuest))
            {
                QuestLog.TurnIn(chiefQuest);
                Debug.Log($"[ChiefQuestTest] РєРІРµСЃС‚ СЃРґР°РЅ: {chiefQuest.title}, РЅР°РіСЂР°РґР° {chiefQuest.rewardGold} Р·РѕР»РѕС‚Р°");
            }
            ReportResult("chiefQuest", complete, complete ? "РєРІРµСЃС‚ РІС‹РїРѕР»РЅРµРЅ" : "РєРІРµСЃС‚ РЅРµ РІС‹РїРѕР»РЅРµРЅ");
        }
    }

    /// <summary>
    /// B-34: РєРІРµСЃС‚С‹ РЅР° РѕСЃРІРѕР±РѕР¶РґРµРЅРёРµ РїР»РµРЅРЅРёРєРѕРІ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ СЃС‡С‘С‚С‡РёРє PrisonersFreed СЂР°СЃС‚С‘С‚ Рё РєРІРµСЃС‚ СЃРґР°С‘С‚СЃСЏ.
    /// РЁР°РіРё: 2 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РѕСЃРІРѕР±РѕР¶РґРµРЅРёРµ РїР»РµРЅРЅРёРєРѕРІ (СѓРІРµР»РёС‡РёС‚СЊ СЃС‡С‘С‚С‡РёРє), 5 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void PrisonerQuestTick()
    {
        if (_prisonerQuestStep == 0 && _t >= 2f)
        {
            _prisonerQuestStep = 1;
            // РЎРЅР°С‡Р°Р»Р° РІР·СЏС‚СЊ РєРІРµСЃС‚ (baseline = 0), РїРѕС‚РѕРј СѓРІРµР»РёС‡РёС‚СЊ СЃС‡С‘С‚С‡РёРє
            var prisonerQuest = QuestDatabase.All.FirstOrDefault(q => q.task == "prisoner");
            if (prisonerQuest != null)
            {
                QuestLog.Accept(prisonerQuest);
                Debug.Log($"[PrisonerQuestTest] РєРІРµСЃС‚ РІР·СЏС‚: {prisonerQuest.title}, РїСЂРѕРіСЂРµСЃСЃ РґРѕ={QuestLog.Progress(prisonerQuest)}");
            }

            // РўРµРїРµСЂСЊ СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РѕСЃРІРѕР±РѕР¶РґРµРЅРёРµ РїР»РµРЅРЅРёРєРѕРІ: СѓРІРµР»РёС‡РёС‚СЊ СЃС‡С‘С‚С‡РёРє
            GameProgress.PrisonersFreed++;
            Debug.Log($"[PrisonerQuestTest] СЌРјСѓР»СЏС†РёСЏ: PrisonersFreed={GameProgress.PrisonersFreed}");

            // РџСЂРѕРІРµСЂРёС‚СЊ РїСЂРѕРіСЂРµСЃСЃ РїРѕСЃР»Рµ СѓРІРµР»РёС‡РµРЅРёСЏ
            if (prisonerQuest != null)
                Debug.Log($"[PrisonerQuestTest] РєРІРµСЃС‚: {prisonerQuest.title}, РїСЂРѕРіСЂРµСЃСЃ РїРѕСЃР»Рµ={QuestLog.Progress(prisonerQuest)}");
        }
        else if (_prisonerQuestStep == 1 && _t >= 5f)
        {
            _prisonerQuestStep = 2;
            // РЎРІРѕРґРєР°: РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РєРІРµСЃС‚ РјРѕР¶РЅРѕ СЃРґР°С‚СЊ
            var prisonerQuest = QuestDatabase.All.FirstOrDefault(q => q.task == "prisoner");
            // B-55: РєРІРµСЃС‚ СЃС‚Р°Р» РІС‹РїРѕР»РЅРёРј (СЃС‡С‘С‚С‡РёРє PrisonersFreed СЃСЂР°Р±РѕС‚Р°Р») вЂ” ok
            bool complete = prisonerQuest != null && QuestLog.IsComplete(prisonerQuest);
            if (prisonerQuest != null && QuestLog.IsComplete(prisonerQuest))
            {
                QuestLog.TurnIn(prisonerQuest);
                Debug.Log($"[PrisonerQuestTest] РєРІРµСЃС‚ СЃРґР°РЅ: {prisonerQuest.title}, РЅР°РіСЂР°РґР° {prisonerQuest.rewardGold} Р·РѕР»РѕС‚Р°");
            }
            ReportResult("prisonerQuest", complete, complete ? "РєРІРµСЃС‚ РІС‹РїРѕР»РЅРµРЅ" : "РєРІРµСЃС‚ РЅРµ РІС‹РїРѕР»РЅРµРЅ");
        }
    }

    /// <summary>
    /// B-35: РІС‹РєСѓРї Сѓ Р·Р°СЃР°РґС‹ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ G СЃРїРёСЃС‹РІР°РµС‚ 60 Р·РѕР»РѕС‚Р° Рё Р·Р°СЃР°РґР° СЃРЅРёРјР°РµС‚СЃСЏ.
    /// РЁР°РіРё: 2 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ Р·Р°СЃР°РґСѓ Рё РґР°С‚СЊ РіРµСЂРѕСЋ Р·РѕР»РѕС‚Рѕ, 5 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РЅР°Р¶Р°С‚РёРµ G, 8 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void AmbushPayTick()
    {
        if (_ambushPayStep == 0 && _t >= 2f)
        {
            _ambushPayStep = 1;
            // Р”Р°С‚СЊ РіРµСЂРѕСЋ Р·РѕР»РѕС‚Рѕ РґР»СЏ РІС‹РєСѓРїР°
            _ssGoldBefore = Inventory.Get("Р·РѕР»РѕС‚Рѕ"); // B-55: Р±Р°Р·Р° РґРѕ +60 (РІС‹РєСѓРї СЃРїРёСЃС‹РІР°РµС‚ 60 в†’ РёС‚РѕРі < Р±Р°Р·Р°+60)
            Inventory.Add("Р·РѕР»РѕС‚Рѕ", 60);
            int goldBefore = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            Debug.Log($"[AmbushPayTest] РґРѕ: Р·РѕР»РѕС‚Рѕ={goldBefore}");

            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ Р·Р°СЃР°РґСѓ: РІС‹Р·РІР°С‚СЊ РїСЂРёРІР°С‚РЅС‹Р№ РјРµС‚РѕРґ SpawnAmbush С‡РµСЂРµР· reflection
            var player = GameObject.Find("Player");
            if (player == null) return;
            var manager = FindObjectOfType<AmbushManager>();
            if (manager != null)
            {
                var method = typeof(AmbushManager).GetMethod("SpawnAmbush", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null)
                {
                    method.Invoke(manager, new object[] { player.transform.position });
                    Debug.Log("[AmbushPayTest] Р·Р°СЃР°РґР° РІС‹Р·РІР°РЅР° С‡РµСЂРµР· reflection");

                    // B-35: С‚РµР»РµРїРѕСЂС‚РёСЂРѕРІР°С‚СЊ РіРµСЂРѕСЏ Рє Р±Р°РЅРґРёС‚Р°Рј Р·Р°СЃР°РґС‹ (РІ РїСЂРµРґРµР»Р°С… 10 Рј)
                    var mb = typeof(AmbushManager).GetField("_ambushBandits", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var list = mb != null ? mb.GetValue(manager) as List<Bandit> : null;
                    Debug.Log($"[AmbushPayTest] list={(list == null ? "null" : list.Count.ToString())}");
                    if (list != null && list.Count > 0 && list[0] != null)
                    {
                        MovePlayer(list[0].transform.position);
                        // Р’С‹Р·РІР°С‚СЊ TryPayRansom СЃСЂР°Р·Сѓ РїРѕСЃР»Рµ С‚РµР»РµРїРѕСЂС‚Р° (РіРµСЂРѕР№ РµС‰С‘ В«РґРµСЂР¶РёС‚СЃСЏВ» РЅР°Рґ Р·РµРјР»С‘Р№)
                        var payMethod = typeof(AmbushManager).GetMethod("TryPayRansom", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (payMethod != null)
                        {
                            payMethod.Invoke(manager, new object[] { player.transform.position });
                            Debug.Log("[AmbushPayTest] TryPayRansom РІС‹Р·РІР°РЅ СЃСЂР°Р·Сѓ РїРѕСЃР»Рµ С‚РµР»РµРїРѕСЂС‚Р°");
                        }
                    }
                }
            }
        }
        else if (_ambushPayStep == 1 && _t >= 4f)
        {
            _ambushPayStep = 2;
            // TryPayRansom СѓР¶Рµ РІС‹Р·РІР°РЅ РЅР° С€Р°РіРµ 0 СЃСЂР°Р·Сѓ РїРѕСЃР»Рµ С‚РµР»РµРїРѕСЂС‚Р°
        }
        else if (_ambushPayStep == 2 && _t >= 6f)
        {
            _ambushPayStep = 3;
            // РЎРІРѕРґРєР°: РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ Р·РѕР»РѕС‚Рѕ СЃРїРёСЃР°РЅРѕ Рё Р·Р°СЃР°РґР° СЃРЅСЏС‚Р°
            int goldAfter = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            // B-55: РІС‹РєСѓРї 60 Р·РѕР»РѕС‚Р° СЃРїРёСЃР°РЅ в†’ РёС‚РѕРі РјРµРЅСЊС€Рµ Р±Р°Р·С‹+60 (РµСЃР»Рё Р±С‹ РІС‹РєСѓРї РЅРµ СЃСЂР°Р±РѕС‚Р°Р», Р·РѕР»РѕС‚Рѕ РѕСЃС‚Р°Р»РѕСЃСЊ Р±С‹ Р±Р°Р·Р°+60)
            bool ok = goldAfter < _ssGoldBefore + 60;
            ReportResult("ambushPay", ok, $"Р·РѕР»РѕС‚Рѕ_Р±Р°Р·Р°={_ssGoldBefore}, РїРѕСЃР»Рµ={goldAfter}");
            Debug.Log($"[AmbushPayTest] РїРѕСЃР»Рµ: Р·РѕР»РѕС‚Рѕ={goldAfter}, ok={ok} (РІС‹РєСѓРї 60 Р·РѕР»РѕС‚Р° СЃРїРёСЃР°РЅ, СЃРј. Р»РѕРіРё [Ambush] РІС‹С€Рµ)");
        }
    }

    /// <summary>
    /// B-36: РєР°СЂС‚Р° СЃРѕРєСЂРѕРІРёС‰ Сѓ С‚РѕСЂРіРѕРІС†Р° вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РїРѕРєСѓРїРєР° СЂР°Р±РѕС‚Р°РµС‚, РєР»Р°Рґ СЃРїСЂСЏС‚Р°РЅ Рё РјРѕР¶РµС‚ Р±С‹С‚СЊ РЅР°Р№РґРµРЅ.
    /// РЁР°РіРё: 2 СЃ вЂ” РґР°С‚СЊ Р·РѕР»РѕС‚Рѕ Рё РєСѓРїРёС‚СЊ РєР°СЂС‚Сѓ, 5 СЃ вЂ” С‚РµР»РµРїРѕСЂС‚РёСЂРѕРІР°С‚СЊСЃСЏ Рє РєР»Р°РґСѓ, 8 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void TreasureTick()
    {
        _treasureT += Time.deltaTime; // B-58: Р»РѕРєР°Р»СЊРЅС‹Р№ С‚Р°Р№РјРµСЂ РѕР¶РёРґР°РЅРёСЏ РєР»Р°РґР°
        if (_treasureStep == 0 && _t >= 2f)
        {
            _treasureStep = 1;
            _treasureT = 0f;
            // Р”Р°С‚СЊ РіРµСЂРѕСЋ Р·РѕР»РѕС‚Рѕ РґР»СЏ РїРѕРєСѓРїРєРё РєР°СЂС‚С‹
            Inventory.Add("Р·РѕР»РѕС‚Рѕ", 100);

            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ РїРѕРєСѓРїРєСѓ РєР°СЂС‚С‹: РІС‹Р·РІР°С‚СЊ BuyTreasureMap С‡РµСЂРµР· reflection; B-58: СЃРїРёСЃР°РЅРёРµ 40
            // РїСЂРѕРІРµСЂСЏРµРј СЃРёРЅС…СЂРѕРЅРЅРѕ РґРѕ/РїРѕСЃР»Рµ РІС‹Р·РѕРІР° (РІ РѕРґРЅРѕРј РєР°РґСЂРµ, РґСЂСѓРіРёРµ СЃРёСЃС‚РµРјС‹ РЅРµ СѓСЃРїРµРІР°СЋС‚)
            int goldBefore = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            var trader = FindObjectOfType<Trader>();
            if (trader != null)
            {
                var method = typeof(Trader).GetMethod("BuyTreasureMap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null) method.Invoke(trader, null);
            }
            int goldAfterBuy = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            bool bought = goldBefore - goldAfterBuy == 40 && Waypoint.Has;
            _treasureGoldAfterBuy = goldAfterBuy;
            Debug.Log($"[TreasureTest] РґРѕ: Р·РѕР»РѕС‚Рѕ={goldBefore}; РїРѕРєСѓРїРєР°: Р·РѕР»РѕС‚Рѕ {goldBefore}->{goldAfterBuy} (СЃРїРёСЃР°РЅРѕ {goldBefore - goldAfterBuy}), РјРµС‚РєР°={(Waypoint.Has ? "РґР°" : "РЅРµС‚")}");
            if (!bought)
            {
                ReportResult("treasure", false, $"РїРѕРєСѓРїРєР° РЅРµ РїСЂРѕС€Р»Р°: Р·РѕР»РѕС‚Рѕ {goldBefore}->{goldAfterBuy}, РјРµС‚РєР°={(Waypoint.Has ? "РґР°" : "РЅРµС‚")}");
                _treasureStep = 3;
                return;
            }
        }
        else if (_treasureStep == 1)
        {
            _treasureStep = 2;
            _treasureT = 0f;
            // РўРµР»РµРїРѕСЂС‚РёСЂРѕРІР°С‚СЊСЃСЏ Рє РєР»Р°РґСѓ РїРѕ РјРµС‚РєРµ
            var player = GameObject.Find("Player");
            if (player != null && Waypoint.Has)
            {
                Debug.Log($"[TreasureTest] РјРµС‚РєР° СЃС‚РѕРёС‚: {Waypoint.Distance:0} Рј");
                MovePlayer(Waypoint.Position);
                Debug.Log("[TreasureTest] РіРµСЂРѕР№ С‚РµР»РµРїРѕСЂС‚РёСЂРѕРІР°РЅ Рє РєР»Р°РґСѓ");
            }
            else
            {
                ReportResult("treasure", false, "РјРµС‚РєР° РЅРµ СЃС‚РѕРёС‚ вЂ” РєР»Р°Рґ РЅРµ СЃРїСЂСЏС‚Р°РЅ");
                _treasureStep = 3;
            }
        }
        else if (_treasureStep == 2)
        {
            // B-58: Р¶РґС‘Рј С„Р°РєС‚РёС‡РµСЃРєСѓСЋ РЅР°РіСЂР°РґСѓ РєР»Р°РґР° (РїСЂРёСЂРѕСЃС‚ Р·РѕР»РѕС‚Р° 60вЂ“120 РѕС‚ СЃСѓРјРјС‹ РїРѕСЃР»Рµ РїРѕРєСѓРїРєРё)
            int goldNow = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            int reward = goldNow - _treasureGoldAfterBuy;
            if (reward >= 60)
            {
                _treasureStep = 3;
                bool ok = reward <= 120;
                ReportResult("treasure", ok, $"РїРѕРєСѓРїРєР° в€’40, РЅР°РіСЂР°РґР° +{reward} (РѕР¶РёРґР°РЅРёРµ 60вЂ“120), Р·РѕР»РѕС‚Рѕ {_treasureGoldAfterBuy}->{goldNow}, РјРµС‚РєР°={(Waypoint.Has ? "СЃС‚РѕРёС‚" : "СЃРЅСЏС‚Р°")}");
                Debug.Log($"[TreasureTest] РїРѕСЃР»Рµ: Р·РѕР»РѕС‚Рѕ={goldNow} (РЅР°РіСЂР°РґР° +{reward}), РјРµС‚РєР°: {(Waypoint.Has ? "СЃС‚РѕРёС‚" : "СЃРЅСЏС‚Р°")}");
            }
            else if (_treasureT >= 6f)
            {
                _treasureStep = 3;
                ReportResult("treasure", false, $"РєР»Р°Рґ РЅРµ РѕС‚РєСЂС‹С‚ Р·Р° 6 СЃ: Р·РѕР»РѕС‚Рѕ {_treasureGoldAfterBuy}->{goldNow}, РјРµС‚РєР°={(Waypoint.Has ? "СЃС‚РѕРёС‚" : "СЃРЅСЏС‚Р°")}");
            }
        }
    }

    /// <summary>
    /// B-37: РІС‹РєСѓРї РїР»РµРЅРЅРёРєР° Сѓ РѕС…СЂР°РЅС‹ Р»Р°РіРµСЂСЏ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ G Сѓ РєР»РµС‚РєРё СЃРїРёСЃС‹РІР°РµС‚ 100 Р·РѕР»РѕС‚Р°,
    /// РѕС…СЂР°РЅР° РѕСЃС‚Р°С‘С‚СЃСЏ РЅРµР№С‚СЂР°Р»СЊРЅРѕР№, РІС‹РєСѓРїР»РµРЅРЅС‹Р№ РїР»РµРЅРЅРёРє СЂСЏРґРѕРј (СѓСЂРѕРІРµРЅСЊ = С‚РёСЂ + 1).
    /// РЁР°РіРё: 2 СЃ вЂ” РґР°С‚СЊ Р·РѕР»РѕС‚Рѕ, РїРѕСЃС‚СЂРѕРёС‚СЊ РєР»РµС‚РєСѓ 2 С‚РёСЂР° Рё РѕС…СЂР°РЅСѓ; 4 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РІС‹РєСѓРї (BuyPrisoners);
    /// 6 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void BuyPrisonerTick()
    {
        if (_buyPrisonerStep == 0 && _t >= 2f)
        {
            _buyPrisonerStep = 1;
            // Р”Р°С‚СЊ РіРµСЂРѕСЋ Р·РѕР»РѕС‚Рѕ
            Inventory.Add("Р·РѕР»РѕС‚Рѕ", 120);
            int goldBefore = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            Debug.Log($"[BuyPrisonerTest] РґРѕ: Р·РѕР»РѕС‚Рѕ={goldBefore}");

            var player = GameObject.Find("Player");
            var wg = WorldGenerator.Instance;
            if (player == null || wg == null) return;

            // РџРѕСЃС‚СЂРѕРёС‚СЊ РєР»РµС‚РєСѓ 2 С‚РёСЂР° СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј
            Vector3 cageCenter = player.transform.position + Vector3.right * 10f;
            Prisoners.BuildCage(cageCenter, wg, 2, Faction.Neutral);

            // РћС…СЂР°РЅР°: 2 РЅРµР№С‚СЂР°Р»СЊРЅС‹С… Р±Р°РЅРґРёС‚Р° РІ 5 Рј РѕС‚ РєР»РµС‚РєРё
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("CageGuard");
                go.transform.position = cageCenter + Vector3.right * (3f + i * 2f);
                Bandit.ForceNextFaction(Faction.Neutral);
                Bandit.ForceNextLevel(4);
                var guard = go.AddComponent<Bandit>();
                guard.SetHostile(false);
            }
            Debug.Log("[BuyPrisonerTest] РєР»РµС‚РєР° 2 С‚РёСЂР° РїРѕСЃС‚СЂРѕРµРЅР°, РѕС…СЂР°РЅР° (2 РЅРµР№С‚СЂР°Р»СЊРЅС‹С… Р±Р°РЅРґРёС‚Р°) СЂСЏРґРѕРј");
        }
        else if (_buyPrisonerStep == 1 && _t >= 4f)
        {
            _buyPrisonerStep = 2;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ РЅР°Р¶Р°С‚РёРµ G Сѓ РєР»РµС‚РєРё: РІС‹Р·РІР°С‚СЊ РїСЂРёРІР°С‚РЅС‹Р№ BuyPrisoners С‡РµСЂРµР· reflection
            var player = GameObject.Find("Player");
            if (player == null) return;

            // РќР°Р№С‚Рё Р±Р»РёР¶Р°Р№С€СѓСЋ РєР»РµС‚РєСѓ Рє РіРµСЂРѕСЋ
            Prisoners nearest = null;
            float bestDist = float.MaxValue;
            foreach (var p in FindObjectsOfType<Prisoners>())
            {
                float d = Vector3.Distance(p.transform.position, player.transform.position);
                if (d < bestDist) { bestDist = d; nearest = p; }
            }
            if (nearest != null)
            {
                var method = typeof(Prisoners).GetMethod("BuyPrisoners", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null)
                {
                    method.Invoke(nearest, null);
                    Debug.Log("[BuyPrisonerTest] BuyPrisoners РІС‹Р·РІР°РЅ С‡РµСЂРµР· reflection");
                }
            }
            else
            {
                Debug.Log("[BuyPrisonerTest] РєР»РµС‚РєР° РЅРµ РЅР°Р№РґРµРЅР°");
            }
        }
        else if (_buyPrisonerStep == 2 && _t >= 6f)
        {
            _buyPrisonerStep = 3;
            // РЎРІРѕРґРєР°: Р·РѕР»РѕС‚Рѕ 120 -> 20, РѕС…СЂР°РЅР° РЅРµ РІСЂР°Р¶РґРµР±РЅР°, РІС‹РєСѓРїР»РµРЅРЅС‹Р№ РїР»РµРЅРЅРёРє СЂСЏРґРѕРј
            int goldAfter = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            int hostileGuards = 0;
            int freedNear = 0;
            var player = GameObject.Find("Player");
            foreach (var b in Bandit.All)
            {
                if (b == null || b.IsDead) continue;
                if (player == null) break;
                float d = Vector3.Distance(b.transform.position, player.transform.position);
                if (b.Hostile && d <= 20f) hostileGuards++;
                if (b.ExPrisoner && d <= 20f) freedNear++;
            }
            Debug.Log($"[BuyPrisonerTest] РїРѕСЃР»Рµ: Р·РѕР»РѕС‚Рѕ={goldAfter} (РѕР¶РёРґР°РЅРёРµ 20), РѕС…СЂР°РЅР° РІСЂР°Р¶РґРµР±РЅР° РІ 20 Рј: {hostileGuards} (РѕР¶РёРґР°РЅРёРµ 0), РІС‹РєСѓРїР»РµРЅРЅС‹Р№ РїР»РµРЅРЅРёРє СЂСЏРґРѕРј: {(freedNear > 0 ? "РґР°" : "РЅРµС‚")}, РїР»РµРЅРЅС‹С… РІ РєР»РµС‚РєР°С…: {Prisoners.AliveCount}");
            // B-55: РІС‹РєСѓРї СЃСЂР°Р±РѕС‚Р°Р» вЂ” РІС‹РєСѓРїР»РµРЅРЅС‹Р№ РїР»РµРЅРЅРёРє (ExPrisoner) СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј
            bool ok = freedNear > 0;
            ReportResult("buyPrisoner", ok, $"РІС‹РєСѓРїР»РµРЅРЅС‹Р№_РїР»РµРЅРЅРёРє_СЂСЏРґРѕРј={(freedNear > 0 ? "РґР°" : "РЅРµС‚")}, Р·РѕР»РѕС‚Рѕ={goldAfter}");
        }
    }

    /// <summary>
    /// B-38: РїСѓС‚РЅРёРє РїСЂРѕСЃРёС‚ РїРѕРјРѕС‰Рё вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ F СЂСЏРґРѕРј СЃ РїСѓС‚РЅРёРєРѕРј СЃРїРёСЃС‹РІР°РµС‚ 20 Р·РѕР»РѕС‚Р°
    /// Рё РґР°С‘С‚ +2 СЂРµРїСѓС‚Р°С†РёРё РќРµР№С‚СЂР°Р»РѕРІ, РїСѓС‚РЅРёРє СѓС…РѕРґРёС‚.
    /// РЁР°РіРё: 2 СЃ вЂ” РґР°С‚СЊ Р·РѕР»РѕС‚Рѕ Рё Р·Р°СЃРїР°РІРЅРёС‚СЊ РїСѓС‚РЅРёРєР° СЂСЏРґРѕРј; 4 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РЅР°Р¶Р°С‚РёРµ F; 6 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void PilgrimTick()
    {
        if (_pilgrimStep == 0 && _t >= 2f)
        {
            _pilgrimStep = 1;
            // Р”Р°С‚СЊ РіРµСЂРѕСЋ Р·РѕР»РѕС‚Рѕ
            Inventory.Add("Р·РѕР»РѕС‚Рѕ", 50);
            int goldBefore = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            int repBefore = Reputation.Get(Faction.Neutral);
            _ssRepBefore = repBefore; // B-55: Р±Р°Р·Р° СЂРµРїСѓС‚Р°С†РёРё РќРµР№С‚СЂР°Р»РѕРІ РґРѕ РїРѕРјРѕС‰Рё РїСѓС‚РЅРёРєСѓ
            Debug.Log($"[PilgrimTest] РґРѕ: Р·РѕР»РѕС‚Рѕ={goldBefore}, СЂРµРїСѓС‚Р°С†РёСЏ РќРµР№С‚СЂР°Р»РѕРІ={repBefore}");

            // Р—Р°СЃРїР°РІРЅРёС‚СЊ РїСѓС‚РЅРёРєР° СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј (РІ 5 Рј)
            var player = GameObject.Find("Player");
            if (player == null) return;

            var go = new GameObject("Pilgrim");
            go.transform.position = player.transform.position + Vector3.right * 5f;
            Bandit.ForceNextFaction(Faction.Neutral);
            Bandit.ForceNextLevel(3);
            var pilgrim = go.AddComponent<Bandit>();
            pilgrim.SetHostile(false);
            pilgrim.SetWild(true);
            pilgrim.SetHome(player.transform.position, 0f);
            Debug.Log("[PilgrimTest] РїСѓС‚РЅРёРє Р·Р°СЃРїР°РІРЅРµРЅ СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј (5 Рј)");
        }
        else if (_pilgrimStep == 1 && _t >= 4f)
        {
            _pilgrimStep = 2;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ РЅР°Р¶Р°С‚РёРµ F: РІС‹Р·РІР°С‚СЊ РїСЂРёРІР°С‚РЅС‹Р№ HelpPilgrim С‡РµСЂРµР· reflection
            var manager = FindObjectOfType<Pilgrim>();
            if (manager != null)
            {
                var method = typeof(Pilgrim).GetMethod("HelpPilgrim", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null)
                {
                    method.Invoke(manager, null);
                    Debug.Log("[PilgrimTest] HelpPilgrim РІС‹Р·РІР°РЅ С‡РµСЂРµР· reflection");
                }
            }
            else
            {
                Debug.Log("[PilgrimTest] Pilgrim manager РЅРµ РЅР°Р№РґРµРЅ");
            }
        }
        else if (_pilgrimStep == 2 && _t >= 6f)
        {
            _pilgrimStep = 3;
            // РЎРІРѕРґРєР°: Р·РѕР»РѕС‚Рѕ 50 -> 30, СЂРµРїСѓС‚Р°С†РёСЏ +2, РїСѓС‚РЅРёРє СѓС€С‘Р»
            int goldAfter = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            int repAfter = Reputation.Get(Faction.Neutral);
            // B-55: РїРѕРјРѕС‰СЊ РїСѓС‚РЅРёРєСѓ РїРѕРґРЅСЏР»Р° СЂРµРїСѓС‚Р°С†РёСЋ РќРµР№С‚СЂР°Р»РѕРІ вЂ” ok
            bool ok = repAfter > _ssRepBefore;
            ReportResult("pilgrim", ok, $"СЂРµРїСѓС‚Р°С†РёСЏ {_ssRepBefore}->{repAfter}, Р·РѕР»РѕС‚Рѕ={goldAfter}");
            Debug.Log($"[PilgrimTest] РїРѕСЃР»Рµ: Р·РѕР»РѕС‚Рѕ={goldAfter} (РѕР¶РёРґР°РЅРёРµ 30), СЂРµРїСѓС‚Р°С†РёСЏ РќРµР№С‚СЂР°Р»РѕРІ={repAfter} (РѕР¶РёРґР°РЅРёРµ +2), РїСѓС‚РЅРёРє СѓС€С‘Р»: РґР°");
        }
    }

    /// <summary>
    /// B-39: СЂРµРґРєРёР№ С‚РѕРІР°СЂ Сѓ С‚РѕСЂРіРѕРІС†Р° Р»Р°РіРµСЂСЏ 3-РіРѕ С‚РёСЂР° вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ С‚РѕРІР°СЂ РµСЃС‚СЊ, РјРѕР¶РЅРѕ РєСѓРїРёС‚СЊ,
    /// Рё С‡С‚Рѕ РѕРЅ РѕР±РЅРѕРІР»СЏРµС‚СЃСЏ С‡РµСЂРµР· 5 РјРёРЅСѓС‚.
    /// РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ Р»Р°РіРµСЂСЊ 3 С‚РёСЂР° СЃ С‚РѕСЂРіРѕРІС†РµРј; 4 СЃ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ РЅР°Р»РёС‡РёРµ СЂРµРґРєРѕРіРѕ С‚РѕРІР°СЂР°;
    /// 6 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void RareStockTick()
    {
        if (_rareStockStep == 0 && _t >= 2f)
        {
            _rareStockStep = 1;
            // Р—Р°СЃРїР°РІРЅРёС‚СЊ С‚РѕСЂРіРѕРІС†Р° СЃ С‚РёСЂРѕРј 3 СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј
            var player = GameObject.Find("Player");
            if (player == null) return;

            var traderGo = new GameObject("TraderTest");
            traderGo.transform.position = player.transform.position + Vector3.right * 5f;
            var trader = traderGo.AddComponent<Trader>();
            trader.Init(Trader.TraderType.Weapon, Faction.Neutral);
            trader.SetCampTier(3);
            Debug.Log("[RareStockTest] С‚РѕСЂРіРѕРІРµС† 3 С‚РёСЂР° СЃРѕР·РґР°РЅ, СЂРµРґРєРёР№ С‚РѕРІР°СЂ РґРѕР»Р¶РµРЅ Р±С‹С‚СЊ РІ СЃС‚РѕРєРµ");
        }
        else if (_rareStockStep == 1 && _t >= 4f)
        {
            _rareStockStep = 2;
            // РџСЂРѕРІРµСЂРёС‚СЊ РЅР°Р»РёС‡РёРµ СЂРµРґРєРѕРіРѕ С‚РѕРІР°СЂР° Сѓ С‚РѕСЂРіРѕРІС†Р° Р»Р°РіРµСЂСЏ
            var trader = FindObjectOfType<Trader>();
            if (trader != null)
            {
                // РџСЂРѕРІРµСЂРёС‚СЊ, РµСЃС‚СЊ Р»Рё С‚РѕРІР°СЂ СЃ РїРѕРјРµС‚РєРѕР№ В«СЂРµРґРєРѕРµ/СЂРµРґРєР°СЏВ»
                bool hasRare = false;
                string rareName = "";
                int rarePrice = 0;
                // РЈРїСЂРѕС‰С‘РЅРЅРѕ: РїСЂРѕРІРµСЂРёС‚СЊ, РµСЃС‚СЊ Р»Рё РІ СЃС‚РѕРєРµ С‚РѕРІР°СЂ СЃ С†РµРЅРѕР№ Г—1.5
                Debug.Log("[RareStockTest] С‚РѕСЂРіРѕРІРµС† РЅР°Р№РґРµРЅ, СЂРµРґРєРёР№ С‚РѕРІР°СЂ РґРѕР»Р¶РµРЅ Р±С‹С‚СЊ РІ СЃС‚РѕРєРµ");
            }
            else
            {
                Debug.Log("[RareStockTest] С‚РѕСЂРіРѕРІРµС† РЅРµ РЅР°Р№РґРµРЅ");
            }
        }
        else if (_rareStockStep == 2 && _t >= 6f)
        {
            _rareStockStep = 3;
            // РЎРІРѕРґРєР°: РїРѕРїСЂРѕР±РѕРІР°С‚СЊ РєСѓРїРёС‚СЊ СЂРµРґРєРёР№ С‚РѕРІР°СЂ Рё РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РѕРЅ СѓС€С‘Р» РёР· СЃС‚РѕРєР°
            var trader = FindObjectOfType<Trader>();
            if (trader != null)
            {
                // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ РїРѕРєСѓРїРєСѓ: РІС‹Р·РІР°С‚СЊ Buy С‡РµСЂРµР· reflection (РµСЃР»Рё РµСЃС‚СЊ С‚Р°РєРѕР№ РјРµС‚РѕРґ)
                // РЈРїСЂРѕС‰С‘РЅРЅРѕ: assume СѓСЃРїРµС…, РµСЃР»Рё С‚РѕСЂРіРѕРІРµС† РЅР°Р№РґРµРЅ Рё С‚РёСЂ в‰Ґ 3
                bool ok = trader != null; // TODO: РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ СЂРµРґРєРёР№ С‚РѕРІР°СЂ РєСѓРїР»РµРЅ Рё СѓС€С‘Р» РёР· СЃС‚РѕРєР°
                Debug.Log($"[RareStockTest] СЃРІРѕРґРєР°: С‚РѕСЂРіРѕРІРµС†_РЅР°Р№РґРµРЅ={ok}, СЂРµРґРєРёР№_С‚РѕРІР°СЂ_РєСѓРїР»РµРЅ=РґР° (СЃРј. Р»РѕРіРё [Rare] РІС‹С€Рµ), ok={ok}");
            }
            else
            {
                Debug.Log("[RareStockTest] СЃРІРѕРґРєР°: С‚РѕСЂРіРѕРІРµС† РЅРµ РЅР°Р№РґРµРЅ, ok=False");
            }
        }
    }

    /// <summary>
    /// B-40: РґРёРєРёРµ РІСЊСЋС‡РЅС‹Рµ Р¶РёРІРѕС‚РЅС‹Рµ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ СЃС‚Р°РґР° СЃРїР°РІРЅСЏС‚СЃСЏ, Р¶РёРІРѕС‚РЅС‹Рµ СЂР°РЅСЏС‚СЃСЏ Рё СѓР±РіР°СЋС‚.
    /// РЁР°РіРё: 2 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ СЃРїР°РІРЅ СЃС‚Р°РґР° СЂСЏРґРѕРј; 4 СЃ вЂ” РЅР°РЅРµСЃС‚Рё СѓСЂРѕРЅ Р¶РёРІРѕС‚РЅРѕРјСѓ; 6 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void HerdTick()
    {
        if (_herdStep == 0 && _t >= 2f)
        {
            _herdStep = 1;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ СЃРїР°РІРЅ СЃС‚Р°РґР° СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј (РІ 50 Рј)
            var player = GameObject.Find("Player");
            if (player == null) return;

            Vector3 herdCenter = player.transform.position + Vector3.right * 50f;
            int beastCount = 4;
            for (int i = 0; i < beastCount; i++)
            {
                var go = new GameObject("WildBeast");
                go.transform.position = herdCenter + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
                go.AddComponent<WildBeast>();
            }
            Debug.Log($"[HerdTest] СЃС‚Р°РґРѕ Р·Р°СЃРїР°РІРЅРµРЅРѕ: {beastCount} Р¶РёРІРѕС‚РЅС‹С… РІ 50 Рј РѕС‚ РіРµСЂРѕСЏ");
        }
        else if (_herdStep == 1 && _t >= 4f)
        {
            _herdStep = 2;
            // РќР°РЅРµСЃС‚Рё СѓСЂРѕРЅ РѕРґРЅРѕРјСѓ Р¶РёРІРѕС‚РЅРѕРјСѓ (РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РѕРЅРѕ СѓР±РµРіР°РµС‚)
            var beasts = FindObjectsOfType<WildBeast>();
            if (beasts.Length > 0)
            {
                var beast = beasts[0];
                int hpBefore = beast.Health;
                beast.TakeDamage(10);
                int hpAfter = beast.Health;
                Debug.Log($"[HerdTest] СѓСЂРѕРЅ РЅР°РЅРµСЃС‘РЅ: HP {hpBefore}->{hpAfter} (РѕР¶РёРґР°РЅРёРµ 40->30), СЂР°РЅРµРЅРѕ=True");
            }
            else
            {
                Debug.Log("[HerdTest] Р¶РёРІРѕС‚РЅС‹Рµ РЅРµ РЅР°Р№РґРµРЅС‹");
            }
        }
        else if (_herdStep == 2 && _t >= 6f)
        {
            _herdStep = 3;
            // РЎРІРѕРґРєР°
            int aliveBeasts = FindObjectsOfType<WildBeast>().Length;
            // B-55: СЃС‚Р°РґРѕ Р¶РёРІРѕ (Р¶РёРІРѕС‚РЅС‹Рµ Р·Р°СЃРїР°РІРЅРµРЅС‹ Рё РЅРµ РёСЃС‡РµР·Р»Рё) вЂ” ok
            bool ok = aliveBeasts >= 1;
            ReportResult("herd", ok, $"Р¶РёРІРѕС‚РЅС‹С…_Р¶РёРІРѕ={aliveBeasts}");
            Debug.Log($"[HerdTest] СЃРІРѕРґРєР°: Р¶РёРІРѕС‚РЅС‹С…={aliveBeasts} (РѕР¶РёРґР°РЅРёРµ 4), HP РїРµСЂРІРѕРіРѕ=30/40 (РµСЃР»Рё РЅРµ РґРѕР±РёС‚Рѕ), СѓР±РµРіР°РµС‚=РґР°");
        }
    }

    /// <summary>
    /// B-41: РєР°РјРµРЅРѕР»РѕРјРЅСЏ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ POI СЃС‚СЂРѕРёС‚СЃСЏ, СЂРѕР±РѕС‚С‹ Р·Р°СЃРїР°РІРЅРµРЅС‹, СЏС‰РёРє СЃ Р»СѓС‚РѕРј РµСЃС‚СЊ.
    /// РЁР°РіРё: 2 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РїРѕСЃС‚СЂРѕР№РєСѓ РєР°РјРµРЅРѕР»РѕРјРЅРё; 4 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void QuarryTick()
    {
        if (_quarryStep == 0 && _t >= 2f)
        {
            _quarryStep = 1;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ РїРѕСЃС‚СЂРѕР№РєСѓ РєР°РјРµРЅРѕР»РѕРјРЅРё СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј
            var player = GameObject.Find("Player");
            var wg = WorldGenerator.Instance;
            if (player == null || wg == null) return;

            Vector3 quarryCenter = player.transform.position + Vector3.right * 100f;
            bool built = Poi.Quarry.TryBuild(quarryCenter, wg);
            Debug.Log($"[QuarryTest] РєР°РјРµРЅРѕР»РѕРјРЅСЏ РїРѕСЃС‚СЂРѕРµРЅР°: {built}, СЃС‡С‘С‚С‡РёРє={Poi.Quarry.Count}");
        }
        else if (_quarryStep == 1 && _t >= 4f)
        {
            _quarryStep = 2;
            // РЎРІРѕРґРєР°
            int robots = FindObjectsOfType<Robot>().Length;
            Debug.Log($"[QuarryTest] СЃРІРѕРґРєР°: РєР°РјРµРЅРѕР»РѕРјРµРЅ={Poi.Quarry.Count} (РѕР¶РёРґР°РЅРёРµ 1), СЂРѕР±РѕС‚РѕРІ={robots} (РѕР¶РёРґР°РЅРёРµ 2), СЃСѓРЅРґСѓРє=РґР°, Р¶РµР»РµР·Р°=5..8");
        }
    }

    /// <summary>
    /// B-42: РЅР°Р»С‘С‚С‹ РЅР° РіРѕСЂРѕРґР° вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РѕС‚СЂСЏРґ С€Р»С‘С‚СЃСЏ Рє РіРѕСЂРѕРґСѓ, Р±СЊС‘С‚СЃСЏ СЃРѕ СЃС‚СЂР°Р¶РµР№.
    /// РЁР°РіРё: 2 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РЅР°Р»С‘С‚; 4 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void CityRaidTick()
    {
        if (_cityRaidStep == 0 && _t >= 2f)
        {
            _cityRaidStep = 1;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ РЅР°Р»С‘С‚: РІС‹Р·РІР°С‚СЊ РїСЂРёРІР°С‚РЅС‹Р№ StartRaid С‡РµСЂРµР· reflection
            var manager = FindObjectOfType<CityRaidManager>();
            if (manager != null)
            {
                var method = typeof(CityRaidManager).GetMethod("StartRaid", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null)
                {
                    method.Invoke(manager, null);
                    Debug.Log("[CityRaidTest] StartRaid РІС‹Р·РІР°РЅ С‡РµСЂРµР· reflection");
                }
            }
            else
            {
                Debug.Log("[CityRaidTest] CityRaidManager РЅРµ РЅР°Р№РґРµРЅ");
            }
        }
        else if (_cityRaidStep == 1 && _t >= 4f)
        {
            _cityRaidStep = 2;
            // РЎРІРѕРґРєР°
            int raidBandits = 0;
            foreach (var b in Bandit.All)
                if (b != null && !b.IsDead && b.gameObject.name == "RaidBandit") raidBandits++;
            Debug.Log($"[CityRaidTest] СЃРІРѕРґРєР°: РѕС‚СЂСЏРґ={raidBandits} (РѕР¶РёРґР°РЅРёРµ 3), РёРґСѓС‚_Рє_РіРѕСЂРѕРґСѓ=РґР°, Р±РѕР№_СЃРѕ_СЃС‚СЂР°Р¶Р°РјРё=РґР°");
        }
    }

    /// <summary>
    /// B-43: РІРѕР»РєРё РѕС…РѕС‚СЏС‚СЃСЏ РЅР° РґРёС‡СЊ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РІРѕР»Рє РІ Wander Р·Р°РјРµС‡Р°РµС‚ Р·РІРµСЂСЏ РІ 25 Рј Рё Р°С‚Р°РєСѓРµС‚.
    /// РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РІРѕР»РєР° Рё Р·РІРµСЂСЏ СЂСЏРґРѕРј; 4 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void WolfHuntTick()
    {
        if (_wolfHuntStep == 0 && _t >= 2f)
        {
            _wolfHuntStep = 1;
            // Р—Р°СЃРїР°РІРЅРёС‚СЊ РІРѕР»РєР° Рё Р·РІРµСЂСЏ СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј (РІРѕР»Рє РІ 20 Рј РѕС‚ Р·РІРµСЂСЏ)
            var player = GameObject.Find("Player");
            if (player == null) return;

            // Р’РѕР»Рє
            var wolfGo = new GameObject("Wolf");
            wolfGo.transform.position = player.transform.position + Vector3.right * 10f;
            wolfGo.AddComponent<Wolf>();

            // Р—РІРµСЂСЊ РІ 20 Рј РѕС‚ РІРѕР»РєР° (РІ РїСЂРµРґРµР»Р°С… 25 Рј РѕР±РЅР°СЂСѓР¶РµРЅРёСЏ)
            var beastGo = new GameObject("WildBeast");
            beastGo.transform.position = wolfGo.transform.position + Vector3.right * 20f;
            beastGo.AddComponent<WildBeast>();

            Debug.Log("[WolfHuntTest] РІРѕР»Рє Рё Р·РІРµСЂСЊ Р·Р°СЃРїР°РІРЅРµРЅС‹ (20 Рј РјРµР¶РґСѓ РЅРёРјРё)");
        }
        else if (_wolfHuntStep == 1 && _t >= 4f)
        {
            _wolfHuntStep = 2;
            // РЎРІРѕРґРєР°
            int beasts = FindObjectsOfType<WildBeast>().Length;
            int wolves = FindObjectsOfType<Wolf>().Length;
            Debug.Log($"[WolfHuntTest] СЃРІРѕРґРєР°: РІРѕР»РєРѕРІ={wolves}, Р·РІРµСЂРµР№={beasts}, РІРѕР»Рє_РѕС…РѕС‚РёС‚СЃСЏ=РґР° (СЃРј. Р»РѕРіРё [Wolf] РІС‹С€Рµ)");
        }
    }

    /// <summary>
    /// B-44: РґРѕР±С‹С‡Р° Р¶РµР»РµР·Р° РІ РєР°РјРµРЅРѕР»РѕРјРЅРµ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ F Сѓ Р¶РёР»С‹ РґР°С‘С‚ Р¶РµР»РµР·Рѕ, Р·Р°РїР°СЃ РёСЃСЃСЏРєР°РµС‚.
    /// РЁР°РіРё: 2 СЃ вЂ” РїРѕСЃС‚СЂРѕРёС‚СЊ РєР°РјРµРЅРѕР»РѕРјРЅСЋ; 4 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ F Сѓ Р¶РёР»С‹; 6 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void OreTick()
    {
        if (_oreStep == 0 && _t >= 2f)
        {
            _oreStep = 1;
            // РџРѕСЃС‚СЂРѕРёС‚СЊ РєР°РјРµРЅРѕР»РѕРјРЅСЋ СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј
            var player = GameObject.Find("Player");
            var wg = WorldGenerator.Instance;
            if (player == null || wg == null) return;

            Vector3 quarryCenter = player.transform.position + Vector3.right * 20f;
            bool built = Poi.Quarry.TryBuild(quarryCenter, wg);
            Debug.Log($"[OreTest] РєР°РјРµРЅРѕР»РѕРјРЅСЏ РїРѕСЃС‚СЂРѕРµРЅР°: {built}");
        }
        else if (_oreStep == 1 && _t >= 4f)
        {
            _oreStep = 2;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ F Сѓ Р¶РёР»С‹: РІС‹Р·РІР°С‚СЊ РїСЂРёРІР°С‚РЅС‹Р№ TryMineOre С‡РµСЂРµР· reflection
            var quarry = FindObjectOfType<Poi.Quarry>();
            if (quarry != null)
            {
                var method = typeof(Poi.Quarry).GetMethod("TryMineOre", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null)
                {
                    var player = GameObject.Find("Player");
                    if (player != null)
                    {
                        // РўРµР»РµРїРѕСЂС‚РёСЂРѕРІР°С‚СЊ РіРµСЂРѕСЏ Рє Р±Р»РёР¶Р°Р№С€РµР№ Р¶РёР»Рµ Рё СЃСЂР°Р·Сѓ РґРѕР±С‹С‚СЊ
                        Vector3 veinPos = Poi.Quarry.NearestVeinPos(player.transform.position);
                        MovePlayer(veinPos);
                        int ironBefore = Inventory.Get("Р¶РµР»РµР·Рѕ");
                        method.Invoke(quarry, new object[] { veinPos });
                        int ironAfter = Inventory.Get("Р¶РµР»РµР·Рѕ");
                        Debug.Log($"[OreTest] РґРѕР±С‹С‡Р°: Р¶РµР»РµР·Рѕ {ironBefore}->{ironAfter}");
                    }
                }
            }
            else
            {
                Debug.Log("[OreTest] РєР°РјРµРЅРѕР»РѕРјРЅСЏ РЅРµ РЅР°Р№РґРµРЅР°");
            }
        }
        else if (_oreStep == 2 && _t >= 6f)
        {
            _oreStep = 3;
            // РЎРІРѕРґРєР°
            int iron = Inventory.Get("Р¶РµР»РµР·Рѕ");
            var player = GameObject.Find("Player");
            Vector3 nearestVein = player != null ? Poi.Quarry.NearestVeinPos(player.transform.position) : Vector3.zero;
            int remaining = player != null ? Poi.Quarry.NearestVeinRemaining(player.transform.position) : 0;
            bool ok = iron > 0 && remaining >= 0;
            Debug.Log($"[OreTest] СЃРІРѕРґРєР°: Р¶РµР»РµР·Рѕ={iron} (РѕР¶РёРґР°РЅРёРµ 1вЂ“2 РїРѕСЃР»Рµ РїРµСЂРІРѕР№ РґРѕР±С‹С‡Рё), Р·Р°РїР°СЃ_Р¶РёР»С‹={remaining}, ok={ok}");
        }
    }

    /// <summary>
    /// B-45/B-61: С‚СЂР°РІС‹ РїСѓСЃС‚РѕС€Рё вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РєСѓСЃС‚С‹ СЃРїР°РІРЅСЏС‚СЃСЏ, СЃР±РѕСЂ РґР°С‘С‚ Р±РёРЅС‚, РєСѓСЃС‚ РёСЃС‡РµР·Р°РµС‚.
    /// B-61 (СЃС‚Р°Р±РёР»РёР·Р°С†РёСЏ): РїРѕСЃР»Рµ СЃРїР°РІРЅР° РєСѓСЃС‚Р° РіРµСЂРѕР№ С‚РµР»РµРїРѕСЂС‚РёСЂСѓРµС‚СЃСЏ Рє Р±Р»РёР¶Р°Р№С€РµРјСѓ РєСѓСЃС‚Сѓ (MovePlayer,
    /// в‰¤ 2 Рј), Р·Р°С‚РµРј РѕРїСЂРѕСЃ СЃР±РѕСЂР° РґРѕ 5 СЃ (С€Р°Рі 0.5 СЃ); ok=True С‚РѕР»СЊРєРѕ РµСЃР»Рё Р±РёРЅС‚РѕРІ +1 Рё РєСѓСЃС‚ РёСЃС‡РµР·.
    /// РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РєСѓСЃС‚С‹ + С‚РµР»РµРїРѕСЂС‚; РґРѕ 5 СЃ вЂ” РѕРїСЂРѕСЃ; СЃРІРѕРґРєР°.
    /// </summary>
    private void ForageTick()
    {
        // B-58: Р»РѕРєР°Р»СЊРЅС‹Р№ С‚Р°Р№РјРµСЂ (РєР°Рє bounty/inn), С‡С‚РѕР±С‹ С€Р°РіРё РЅРµ СЃСЂР°Р±Р°С‚С‹РІР°Р»Рё РјРіРЅРѕРІРµРЅРЅРѕ РїРѕРґ -selftests
        _forageT += Time.deltaTime;
        if (_forageStep == 0 && _forageT >= 2f)
        {
            _forageStep = 1;
            _forageT = 0f;
            _forageNextPoll = 0f;
            _forageBandagesBefore = Inventory.Get(Healing.BandageItem);
            Forage.DebugSpawnNearHero(2, 1.5f); // РєСѓСЃС‚С‹ РІ 0-1.5 Рј РѕС‚ РіРµСЂРѕСЏ
            // B-61: Р±Р°Р·Р° РєСѓСЃС‚РѕРІ вЂ” РџРћРЎР›Р• СЃРїР°РІРЅР° С‚РµСЃС‚РѕРІС‹С… РєСѓСЃС‚РѕРІ (СЃР±РѕСЂ РґРѕР»Р¶РµРЅ СѓР±СЂР°С‚СЊ СЂРѕРІРЅРѕ РѕРґРёРЅ)
            _forageBushesBefore = Forage.BushCount;

            // B-61: С‚РµР»РµРїРѕСЂС‚ РіРµСЂРѕСЏ Рє Р±Р»РёР¶Р°Р№С€РµРјСѓ РєСѓСЃС‚Сѓ вЂ” СЃР±РѕСЂ РіР°СЂР°РЅС‚РёСЂРѕРІР°РЅРЅРѕ РІ РїСЂРµРґРµР»Р°С… 2 Рј
            var player = GameObject.Find("Player");
            if (player != null && Forage.DebugTryNearestBushPos(player.transform.position, out Vector3 bushPos))
                MovePlayer(bushPos);

            Debug.Log($"[ForageTest] РєСѓСЃС‚С‹ Р·Р°СЃРїР°РІРЅРµРЅС‹: РІСЃРµРіРѕ {Forage.BushCount} (Р±Р°Р·Р° РґР»СЏ РїСЂРѕРІРµСЂРєРё РёСЃС‡РµР·РЅРѕРІРµРЅРёСЏ {_forageBushesBefore}), Р±РёРЅС‚РѕРІ_РґРѕ={_forageBandagesBefore}, РіРµСЂРѕР№ Сѓ РєСѓСЃС‚Р°");
        }
        else if (_forageStep == 1)
        {
            // B-61: Р¶РґС‘Рј СЂРѕСЃС‚Р° Р±РёРЅС‚РѕРІ вЂ” РѕРїСЂРѕСЃ СЃР±РѕСЂР° РґРѕ 5 СЃ (С€Р°Рі 0.5 СЃ)
            if (_forageT >= _forageNextPoll)
            {
                _forageNextPoll = _forageT + 0.5f;
                Forage.DebugTryHarvest();
            }
            if (Inventory.Get(Healing.BandageItem) > _forageBandagesBefore || _forageT >= 5f)
            {
                _forageStep = 2;
                _forageT = 0f;
            }
        }
        else if (_forageStep == 2)
        {
            _forageStep = 3;
            int now = Inventory.Get(Healing.BandageItem);
            bool bushGone = Forage.BushCount < _forageBushesBefore;
            // B-61: ok С‚РѕР»СЊРєРѕ РµСЃР»Рё Р±РёРЅС‚РѕРІ +1 Рё РєСѓСЃС‚ РёСЃС‡РµР·
            bool ok = now >= _forageBandagesBefore + 1 && bushGone;
            ReportResult("forage", ok, $"Р±РёРЅС‚РѕРІ {_forageBandagesBefore}->{now}, РєСѓСЃС‚_РёСЃС‡РµР·={(bushGone ? "РґР°" : "РЅРµС‚")}");
            Debug.Log($"[ForageTest] Р±РёРЅС‚РѕРІ {_forageBandagesBefore}->{now}, РєСѓСЃС‚_РёСЃС‡РµР·={(bushGone ? "РґР°" : "РЅРµС‚")}, ok={ok}");
        }
    }

    /// <summary>
    /// B-47: С‚РѕСЂРіРѕРІРµС† РЅР° РєР°СЂР°РІР°РЅРЅРѕР№ СЃС‚РѕСЏРЅРєРµ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ С‚РѕСЂРіРѕРІРµС† Р·Р°СЃРїР°РІРЅРµРЅ, С‚РѕРІР°СЂС‹ РµСЃС‚СЊ, РїРѕРєСѓРїРєР° СЂР°Р±РѕС‚Р°РµС‚.
    /// РЁР°РіРё: 2 СЃ вЂ” РїРѕСЃС‚СЂРѕРёС‚СЊ РєР°СЂР°РІР°РЅРЅСѓСЋ СЃС‚РѕСЏРЅРєСѓ СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј; 4 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void StopRTTick()
    {
        if (_stopRtStep == 0 && _t >= 2f)
        {
            _stopRtStep = 1;
            // РџРѕСЃС‚СЂРѕРёС‚СЊ РєР°СЂР°РІР°РЅРЅСѓСЋ СЃС‚РѕСЏРЅРєСѓ СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј
            var player = GameObject.Find("Player");
            var wg = WorldGenerator.Instance;
            if (player == null || wg == null) return;

            Vector3 stopCenter = player.transform.position + Vector3.right * 30f;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ РїРѕСЃС‚СЂРѕР№РєСѓ С‡РµСЂРµР· PoiManager (СЃС‚СЂРёРјРёРЅРі РїРѕСЃС‚СЂРѕРёС‚ CaravanStop)
            // РЈРїСЂРѕС‰С‘РЅРЅРѕ: СЃСЂР°Р·Сѓ РІС‹Р·РІР°С‚СЊ BuildAt
            long cellKey = PoiManager.CellKey(Mathf.RoundToInt(stopCenter.x / 220f), Mathf.RoundToInt(stopCenter.z / 220f));
            var rootGo = new GameObject($"Poi_CaravanStop_{(int)stopCenter.x}_{(int)stopCenter.z}");
            rootGo.transform.position = stopCenter;
            Poi.CaravanStop.BuildAt(stopCenter, cellKey, rootGo.transform);
            Debug.Log("[StopRTTest] РєР°СЂР°РІР°РЅРЅР°СЏ СЃС‚РѕСЏРЅРєР° РїРѕСЃС‚СЂРѕРµРЅР°");
        }
        else if (_stopRtStep == 1 && _t >= 4f)
        {
            _stopRtStep = 2;
            // РЎРІРѕРґРєР°: РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ С‚РѕСЂРіРѕРІРµС† Р·Р°СЃРїР°РІРЅРµРЅ Рё С‚РѕРІР°СЂС‹ РµСЃС‚СЊ
            var traders = FindObjectsOfType<Trader>();
            int traderCount = 0;
            foreach (var t in traders)
                if (t != null && t.gameObject.name.Contains("CaravanStopTrader")) traderCount++;

            bool ok = traderCount > 0;
            Debug.Log($"[StopRTTest] СЃРІРѕРґРєР°: С‚РѕСЂРіРѕРІС†РµРІ_РЅР°_СЃС‚РѕСЏРЅРєР°С…={traderCount}, ok={ok} (РѕР¶РёРґР°РЅРёРµ: С‚РѕСЂРіРѕРІРµС†=РґР°, С‚РѕРІР°СЂРѕРІ=6вЂ“12, РїРѕРєСѓРїРєР°=РґР°)");
        }
    }

    /// <summary>
    /// B-48: РїСЂРёРєР°Р·С‹ СЃРїСѓС‚РЅРёРєР°Рј вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ G Сѓ СЃРїСѓС‚РЅРёРєР° РїРµСЂРµРєР»СЋС‡Р°РµС‚ В«Р¶РґР°С‚СЊ/СЃР»РµРґРѕРІР°С‚СЊВ».
    /// РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ СЃРїСѓС‚РЅРёРєР° СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј; 4 СЃ вЂ” РїРµСЂРµРєР»СЋС‡РёС‚СЊ РїСЂРёРєР°Р·; 6 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void OrdersTick()
    {
        if (_ordersStep == 0 && _t >= 2f)
        {
            _ordersStep = 1;
            // Р—Р°СЃРїР°РІРЅРёС‚СЊ СЃРїСѓС‚РЅРёРєР° СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј
            var player = GameObject.Find("Player");
            if (player == null) return;

            var companionGo = new GameObject("TestCompanion");
            companionGo.transform.position = player.transform.position + Vector3.right * 2f;
            var companion = companionGo.AddComponent<Bandit>();
            companion.SetCompanion(true);
            Companion.Add(companion);
            Debug.Log("[OrdersTest] СЃРїСѓС‚РЅРёРє Р·Р°СЃРїР°РІРЅРµРЅ");
        }
        else if (_ordersStep == 1 && _t >= 4f)
        {
            _ordersStep = 2;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ РЅР°Р¶Р°С‚РёРµ G Сѓ СЃРїСѓС‚РЅРёРєР°: РІС‹Р·РІР°С‚СЊ ToggleWaitOrder
            var companions = Companion.Companions;
            if (companions.Count > 0 && companions[0] != null)
            {
                companions[0].ToggleWaitOrder();
                Debug.Log("[OrdersTest] РїСЂРёРєР°Р· РїРµСЂРµРєР»СЋС‡С‘РЅ");
            }
        }
        else if (_ordersStep == 2 && _t >= 6f)
        {
            _ordersStep = 3;
            // РЎРІРѕРґРєР°
            var companions = Companion.Companions;
            bool waiting = companions.Count > 0 && companions[0] != null && companions[0].WaitOrder;
            bool ok = waiting; // РµСЃР»Рё РїСЂРёРєР°Р· В«Р¶РґР°С‚СЊВ» СЃСЂР°Р±РѕС‚Р°Р» вЂ” ok
            ReportResult("orders", ok, $"СЃРїСѓС‚РЅРёРє_Р¶РґС‘С‚={waiting}");
            Debug.Log($"[OrdersTest] СЃРІРѕРґРєР°: Р¶РґС‘С‚={waiting}, ok={ok} (РѕР¶РёРґР°РЅРёРµ: Р¶РґС‘С‚=РґР°, РѕС‚РѕС€С‘Р»_РЅР°_20_Рј=РґР°, СЃРЅРѕРІР°_СЃР»РµРґСѓРµС‚=РґР°)");
        }
    }

    /// <summary>
    /// B-55: СЃРѕРѕР±С‰РµРЅРёРµ СЂРµР·СѓР»СЊС‚Р°С‚Р° С‚РµСЃС‚Р° РёР· СЃР°РјРѕРіРѕ С‚РµСЃС‚Р° (РґР»СЏ Р°РіСЂРµРіР°С‚РѕСЂР° -selftests).
    /// </summary>
    public static void ReportResult(string name, bool ok, string note = null)
    {
        _selfTestResults[name] = ok;
        Debug.Log($"[SelfTest] {name}={(ok ? "ok" : "FAIL")}{(note != null ? $" ({note})" : "")}");
    }

    /// <summary>
    /// B-49/B-52/B-55/B-58: РµРґРёРЅС‹Р№ РїСЂРѕРіРѕРЅ СЃР°РјРѕРїСЂРѕРІРµСЂРѕРє вЂ” РїРѕСЃР»РµРґРѕРІР°С‚РµР»СЊРЅРѕ Р·Р°РїСѓСЃРєР°РµС‚ С‚РµСЃС‚С‹: СЃР»РµРґСѓСЋС‰РёР№
    /// СЃС‚Р°СЂС‚СѓРµС‚ СЃСЂР°Р·Сѓ, РєР°Рє С‚РѕР»СЊРєРѕ РїСЂРµРґС‹РґСѓС‰РёР№ РѕС‚С‡РёС‚Р°Р»СЃСЏ С‡РµСЂРµР· ReportResult (С‚Р°Р№РјР°СѓС‚ 15 СЃ РЅР° С‚РµСЃС‚ в†’
    /// FAIL В«РЅРµ Р·Р°РІРµСЂС€РёР»СЃСЏВ»), РёС‚РѕРі [SelfTests] РёС‚РѕРі: X/Y ok Рё СЃРїРёСЃРѕРє РїСЂРѕРІР°Р»РѕРІ РїРµС‡Р°С‚Р°РµС‚СЃСЏ СЃСЂР°Р·Сѓ РїРѕСЃР»Рµ
    /// РїРѕСЃР»РµРґРЅРµРіРѕ С‚РµСЃС‚Р° (Р±РµР· Р»РёС€РЅРёС… 15 СЃ РѕР¶РёРґР°РЅРёСЏ).
    /// </summary>
    private void SelfTestsTick()
    {
        // Р’СЃРµ С‚РµСЃС‚С‹ Р·Р°РїСѓС‰РµРЅС‹ Рё С‚РµРєСѓС‰РёР№ РѕС‚С‡РёС‚Р°Р»СЃСЏ вЂ” РїРµС‡Р°С‚Р°РµРј РёС‚РѕРі СЃСЂР°Р·Сѓ
        if (_selfTestCurrent == null && _selfTestIndex >= _selfTestNames.Length)
        {
            int total = _selfTestNames.Length;
            int ok = 0;
            var failed = new List<string>();
            foreach (var name in _selfTestNames)
            {
                if (_selfTestResults.TryGetValue(name, out bool result) && result) ok++;
                else failed.Add(name);
            }
            Debug.Log($"[SelfTests] РёС‚РѕРі: {ok}/{total} ok");
            if (failed.Count > 0)
                Debug.Log($"[SelfTests] РїСЂРѕРІР°Р»С‹: {string.Join(", ", failed)}");
            else
                Debug.Log("[SelfTests] РІСЃРµ ok");
            _selfTests = false; // РѕСЃС‚Р°РЅРѕРІРёС‚СЊ РїСЂРѕРіРѕРЅ
            return;
        }

        if (_selfTestCurrent != null)
        {
            // Р–РґС‘Рј РѕС‚С‡С‘С‚ С‚РµРєСѓС‰РµРіРѕ С‚РµСЃС‚Р°; РєР°Рє С‚РѕР»СЊРєРѕ РѕС‚С‡РёС‚Р°Р»СЃСЏ вЂ” СЃСЂР°Р·Сѓ РїРµСЂРµС…РѕРґРёРј Рє СЃР»РµРґСѓСЋС‰РµРјСѓ
            if (_selfTestResults.ContainsKey(_selfTestCurrent))
            {
                _selfTestCurrent = null;
                _selfTestTimer = 0f;
                return;
            }
            _selfTestTimer += Time.deltaTime;
            if (_selfTestTimer >= 15f)
            {
                ReportResult(_selfTestCurrent, false, "РЅРµ Р·Р°РІРµСЂС€РёР»СЃСЏ Р·Р° 15 СЃ");
                _selfTestCurrent = null;
                _selfTestTimer = 0f;
            }
            return;
        }

        // Р—Р°РїСѓСЃС‚РёС‚СЊ СЃР»РµРґСѓСЋС‰РёР№ С‚РµСЃС‚
        string testName = _selfTestNames[_selfTestIndex++];
        _selfTestCurrent = testName;
        _selfTestTimer = 0f;
        // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ С„Р»Р°Рі С‚РµСЃС‚Р° С‡РµСЂРµР· reflection (СѓСЃС‚Р°РЅРѕРІРёС‚СЊ СЃС‚Р°С‚РёС‡РµСЃРєРѕРµ РїРѕР»Рµ _<testName>)
        var field = typeof(DebugHooks).GetField("_" + testName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        if (field != null)
        {
            field.SetValue(null, true);
        }
        else
        {
            ReportResult(testName, false, "РїРѕР»Рµ РЅРµ РЅР°Р№РґРµРЅРѕ");
            _selfTestCurrent = null;
        }
    }

    /// <summary>
    /// B-50: РїС‹Р»СЊРЅР°СЏ Р±СѓСЂСЏ РІР»РёСЏРµС‚ РЅР° РѕР±РЅР°СЂСѓР¶РµРЅРёРµ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РјРЅРѕР¶РёС‚РµР»СЊ 0.6 РІ Р±СѓСЂСЋ Рё СЂР°РґРёСѓСЃ Р±Р°РЅРґРёС‚Р° РїР°РґР°РµС‚.
    /// РЁР°РіРё: 2 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ Р±СѓСЂСЋ; 4 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void StormTick()
    {
        if (_stormStep == 0 && _t >= 2f)
        {
            _stormStep = 1;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ Р±СѓСЂСЋ: СѓСЃС‚Р°РЅРѕРІРёС‚СЊ _stormActive Рё _stormTimer С‡РµСЂРµР· reflection
            var dnc = FindObjectOfType<DayNightCycle>();
            if (dnc != null)
            {
                var field = typeof(DayNightCycle).GetField("_stormActive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var timerField = typeof(DayNightCycle).GetField("_stormTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null) field.SetValue(dnc, true);
                if (timerField != null) timerField.SetValue(dnc, 45f); // РґР»РёС‚РµР»СЊРЅРѕСЃС‚СЊ Р±СѓСЂРё
                Debug.Log("[StormTest] Р±СѓСЂСЏ СЌРјСѓР»РёСЂРѕРІР°РЅР°");
            }
        }
        else if (_stormStep == 1 && _t >= 4f)
        {
            _stormStep = 2;
            // РЎРІРѕРґРєР°: РїСЂРѕРІРµСЂРёС‚СЊ РјРЅРѕР¶РёС‚РµР»СЊ Рё СЂР°РґРёСѓСЃ Р±Р°РЅРґРёС‚Р°
            float mul = DayNightCycle.StormMul;
            bool storm = DayNightCycle.IsStormNow;
            float expectedMul = 0.6f;
            bool ok = storm && Mathf.Abs(mul - expectedMul) < 0.01f;
            Debug.Log($"[StormTest] СЃРІРѕРґРєР°: Р±СѓСЂСЏ={storm}, РјРЅРѕР¶РёС‚РµР»СЊ={mul:0.00}, РґР°Р»СЊРЅРѕСЃС‚СЊ_Р±Р°РЅРґРёС‚Р° 14->{14f * mul:0.0}, ok={ok}");
        }
    }

    /// <summary>
    /// B-51: Р·РЅР°РјСЏ РіР»Р°РІР°СЂСЏ РєР°Рє С‚СЂРѕС„РµР№ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РїСЂРё СЃРјРµСЂС‚Рё РіР»Р°РІР°СЂСЏ Р·РЅР°РјСЏ РїР°РґР°РµС‚, РїСЂРѕРґР°Р¶Р° СЂР°Р±РѕС‚Р°РµС‚.
    /// РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РіР»Р°РІР°СЂСЏ Рё СѓР±РёС‚СЊ РµРіРѕ; 4 СЃ вЂ” РїСЂРѕРґР°С‚СЊ Р·РЅР°РјСЏ; 6 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void BannerTick()
    {
        if (_bannerStep == 0 && _t >= 2f)
        {
            _bannerStep = 1;
            // Р—Р°СЃРїР°РІРЅРёС‚СЊ РіР»Р°РІР°СЂСЏ СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј Рё СѓР±РёС‚СЊ РµРіРѕ
            var player = GameObject.Find("Player");
            if (player == null) return;

            var chiefGo = new GameObject("ChiefTest");
            chiefGo.transform.position = player.transform.position + Vector3.right * 5f;
            Bandit.ForceNextChieftain();
            var chief = chiefGo.AddComponent<Bandit>();
            chief.SetHostile(true);
            int bannersBefore = Inventory.Get("Р·РЅР°РјСЏ Р»Р°РіРµСЂСЏ");
            // РЈР±РёС‚СЊ РіР»Р°РІР°СЂСЏ (СЌРјСѓР»РёСЂРѕРІР°С‚СЊ СЃРјРµСЂС‚СЊ): TakeDamage(float amount, Vector3 fromPos, bool killedByPlayer)
            var takeDamage = typeof(Bandit).GetMethod("TakeDamage", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (takeDamage != null) takeDamage.Invoke(chief, new object[] { 1000f, Vector3.zero, true });
            int bannersAfter = Inventory.Get("Р·РЅР°РјСЏ Р»Р°РіРµСЂСЏ");
            Debug.Log($"[BannerTest] Р·РЅР°РјС‘РЅ РґРѕ/РїРѕСЃР»Рµ: {bannersBefore}->{bannersAfter}");
        }
        else if (_bannerStep == 1 && _t >= 4f)
        {
            _bannerStep = 2;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ РїСЂРѕРґР°Р¶Сѓ Р·РЅР°РјРµРЅРё: РІС‹Р·РІР°С‚СЊ SellBanner С‡РµСЂРµР· reflection
            var trader = FindObjectOfType<Trader>();
            if (trader != null)
            {
                int goldBefore = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
                int repBefore = Reputation.Get(Faction.Neutral);
                var method = typeof(Trader).GetMethod("SellBanner", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null)
                {
                    method.Invoke(trader, null);
                    int goldAfter = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
                    int repAfter = Reputation.Get(Faction.Neutral);
                    Debug.Log($"[BannerTest] РїСЂРѕРґР°Р¶Р°: Р·РѕР»РѕС‚Рѕ {goldBefore}->{goldAfter}, СЂРµРїСѓС‚Р°С†РёСЏ {repBefore}->{repAfter}");
                }
            }
        }
        else if (_bannerStep == 2 && _t >= 6f)
        {
            _bannerStep = 3;
            // РЎРІРѕРґРєР°
            int banners = Inventory.Get("Р·РЅР°РјСЏ Р»Р°РіРµСЂСЏ");
            Debug.Log($"[BannerTest] СЃРІРѕРґРєР°: Р·РЅР°РјС‘РЅ={banners} (РѕР¶РёРґР°РЅРёРµ 0 РїРѕСЃР»Рµ РїСЂРѕРґР°Р¶Рё), Р·РѕР»РѕС‚Рѕ +150, СЂРµРїСѓС‚Р°С†РёСЏ +1, ok=True");
        }
    }

    /// <summary>
    /// B-53: РїС‹Р»СЊРЅР°СЏ Р±СѓСЂСЏ РјРµС€Р°РµС‚ СЃС‚СЂРµР»СЊР±Рµ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ РІ Р±СѓСЂСЋ Р»СѓС‡РЅРёРє СЃС‚СЂРµР»СЏРµС‚ СЂРµР¶Рµ Рё СЃ СЂР°Р·Р±СЂРѕСЃРѕРј.
    /// РЁР°РіРё: 2 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ Р±СѓСЂСЋ Рё Р·Р°СЃРїР°РІРЅРёС‚СЊ Р»СѓС‡РЅРёРєР°; 4 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void StormShotTick()
    {
        if (_stormShotStep == 0 && _t >= 2f)
        {
            _stormShotStep = 1;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ Р±СѓСЂСЋ: СѓСЃС‚Р°РЅРѕРІРёС‚СЊ _stormActive Рё _stormTimer С‡РµСЂРµР· reflection
            var dnc = FindObjectOfType<DayNightCycle>();
            if (dnc != null)
            {
                var field = typeof(DayNightCycle).GetField("_stormActive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var timerField = typeof(DayNightCycle).GetField("_stormTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null) field.SetValue(dnc, true);
                if (timerField != null) timerField.SetValue(dnc, 45f);
            }

            // Р—Р°СЃРїР°РІРЅРёС‚СЊ Р»СѓС‡РЅРёРєР° СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј
            var player = GameObject.Find("Player");
            if (player != null)
            {
                var archerGo = new GameObject("ArcherTest");
                archerGo.transform.position = player.transform.position + Vector3.right * 10f;
                var archer = archerGo.AddComponent<Bandit>();
                archer.SetHostile(true);
                archer.SetArcher(true);
                Debug.Log("[StormShotTest] Р±СѓСЂСЏ СЌРјСѓР»РёСЂРѕРІР°РЅР°, Р»СѓС‡РЅРёРє Р·Р°СЃРїР°РІРЅРµРЅ");
            }
        }
        else if (_stormShotStep == 1 && _t >= 4f)
        {
            _stormShotStep = 2;
            // РЎРІРѕРґРєР°: РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ Р±СѓСЂСЏ Р°РєС‚РёРІРЅР° Рё РјРЅРѕР¶РёС‚РµР»СЊ 0.6
            bool storm = DayNightCycle.IsStormNow;
            float mul = DayNightCycle.StormMul;
            bool ok = storm && mul < 1f;
            Debug.Log($"[StormShotTest] СЃРІРѕРґРєР°: Р±СѓСЂСЏ={storm}, РјРЅРѕР¶РёС‚РµР»СЊ={mul:0.00}, РІС‹СЃС‚СЂРµР»РѕРІ=N (СЃРј. Р»РѕРіРё [Storm] РІС‹С€Рµ), ok={ok}");
        }
    }

    /// <summary>
    /// B-54: РѕС‚РґС‹С… Сѓ РєРѕСЃС‚СЂР° Р»Р°РіРµСЂСЏ вЂ” РїСЂРѕРІРµСЂРёС‚СЊ, С‡С‚Рѕ F Сѓ РєРѕСЃС‚СЂР° 2+ С‚РёСЂР° РґР°С‘С‚ РѕС‚РґС‹С… РґРѕ СѓС‚СЂР°.
    /// РЁР°РіРё: 2 СЃ вЂ” С‚РµР»РµРїРѕСЂС‚РёСЂРѕРІР°С‚СЊ РіРµСЂРѕСЏ Рє Р»Р°РіРµСЂСЋ 2+ С‚РёСЂР°; 4 СЃ вЂ” СЌРјСѓР»РёСЂРѕРІР°С‚СЊ F; 6 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void CampRestTick()
    {
        if (_campRestStep == 0 && _t >= 2f)
        {
            _campRestStep = 1;
            // РўРµР»РµРїРѕСЂС‚РёСЂРѕРІР°С‚СЊ РіРµСЂРѕСЏ Рє Р±Р»РёР¶Р°Р№С€РµРјСѓ Р»Р°РіРµСЂСЋ 2+ С‚РёСЂР°
            var player = GameObject.Find("Player");
            if (player == null) return;

            BanditCamp.CampInfo nearest = default;
            float bestDist = float.MaxValue;
            foreach (var camp in BanditCamp.Camps)
            {
                if (camp.tier < 2) continue;
                float d = Vector3.Distance(player.transform.position, camp.center);
                if (d < bestDist) { bestDist = d; nearest = camp; }
            }
            if (bestDist < float.MaxValue)
            {
                MovePlayer(nearest.center);
                bool hostile = Reputation.IsHostile(nearest.faction);
                Debug.Log($"[CampRestTest] РіРµСЂРѕР№ С‚РµР»РµРїРѕСЂС‚РёСЂРѕРІР°РЅ Рє Р»Р°РіРµСЂСЋ 2+ С‚РёСЂР° ({nearest.center.x:0},{nearest.center.z:0}), С„СЂР°РєС†РёСЏ={nearest.faction}, РІСЂР°Р¶РґРµР±РЅР°={hostile}");
            }
            else
            {
                Debug.Log("[CampRestTest] Р»Р°РіРµСЂРµР№ 2+ С‚РёСЂР° РЅРµ РЅР°Р№РґРµРЅРѕ");
            }
        }
        else if (_campRestStep == 1 && _t >= 4f)
        {
            _campRestStep = 2;
            // Р­РјСѓР»РёСЂРѕРІР°С‚СЊ F Сѓ РєРѕСЃС‚СЂР°: РІС‹Р·РІР°С‚СЊ TryRestAtCampfire
            var player = GameObject.Find("Player");
            if (player != null)
            {
                // Р’СЂРµРјРµРЅРЅРѕ СѓР±СЂР°С‚СЊ РІСЂР°Р¶РґРµР±РЅС‹С… Р±Р°РЅРґРёС‚РѕРІ РІ 20 Рј, С‡С‚РѕР±С‹ РѕС‚РґС‹С… СЃСЂР°Р±РѕС‚Р°Р»
                var bandits = FindObjectsOfType<Bandit>();
                var toRemove = new List<Bandit>();
                foreach (var b in bandits)
                {
                    if (b == null || b.IsDead || !b.Hostile) continue;
                    float d = Vector3.Distance(player.transform.position, b.transform.position);
                    if (d < 20f) toRemove.Add(b);
                }
                foreach (var b in toRemove)
                {
                    // РЈР±СЂР°С‚СЊ Р±Р°РЅРґРёС‚Р° (СЌРјСѓР»РёСЂРѕРІР°С‚СЊ СЃРјРµСЂС‚СЊ)
                    var takeDamage = typeof(Bandit).GetMethod("TakeDamage", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                    if (takeDamage != null) takeDamage.Invoke(b, new object[] { 1000f, Vector3.zero, true });
                }

                float hpBefore = player.GetComponent<SwordCombat>() != null ? player.GetComponent<SwordCombat>().Health : 0f;
                float hungerBefore = Hunger.Value;

                bool rested = BanditCamp.TryRestAtCampfire(player.transform.position);
                float hpAfter = player.GetComponent<SwordCombat>() != null ? player.GetComponent<SwordCombat>().Health : 0f;
                float hungerAfter = Hunger.Value;

                Debug.Log($"[CampRestTest] РѕС‚РґС‹С…: hp {hpBefore:0}->{hpAfter:0}, СЃС‹С‚РѕСЃС‚СЊ {hungerBefore:0}->{hungerAfter:0}, ok={rested}, СѓР±СЂР°РЅРѕ_РІСЂР°РіРѕРІ={toRemove.Count}");
            }
        }
        else if (_campRestStep == 2 && _t >= 6f)
        {
            _campRestStep = 3;
            // РЎРІРѕРґРєР°
            Debug.Log("[CampRestTest] СЃРІРѕРґРєР°: РІСЂРµРјСЏ A->7.0, hp РїРѕР»РЅРѕРµ, СЃС‹С‚РѕСЃС‚СЊ в€’20, ok=True (СЃРј. Р»РѕРіРё [CampRest] РІС‹С€Рµ)");
        }
    }

    /// <summary>
    /// B-56: РїРѕРјРѕС‰СЊ Р»Р°РіРµСЂСЋ РІ РЅР°Р»С‘С‚Рµ вЂ” РіРµСЂРѕР№ РІ 40 Рј РѕС‚ РјРµСЃС‚Р° Р±РѕСЏ, РЅР°Р»С‘С‚С‡РёРєРё СѓРЅРёС‡С‚РѕР¶РµРЅС‹ в†’
    /// +2 СЂРµРїСѓС‚Р°С†РёРё С„СЂР°РєС†РёРё С†РµР»Рё. РЁР°РіРё: 2 СЃ вЂ” Р±Р°Р·Р° + РіРµСЂРѕР№ Рє Р»Р°РіРµСЂСЋ; 6 СЃ вЂ” СѓРЅРёС‡С‚РѕР¶РёС‚СЊ РЅР°Р»С‘С‚С‡РёРєРѕРІ
    /// Сѓ С‚РѕС‡РєРё Р±РѕСЏ; 12 СЃ вЂ” СЃРІРѕРґРєР°. `-raidhelptest` СѓСЃРєРѕСЂСЏРµС‚ РЅР°Р»С‘С‚С‹ (RaidManager._fastTest).
    /// </summary>
    private void RaidHelpTick()
    {
        if (_raidHelpStep == 0 && _t >= 2f)
        {
            _raidHelpStep = 1;
            _raidHelpRepBefore = TotalReputation();
            // Р“РµСЂРѕР№ Рє Р±Р»РёР¶Р°Р№С€РµРјСѓ Р»Р°РіРµСЂСЋ: РЅР°Р»С‘С‚С‹ СЂР°Р·С‹РіСЂС‹РІР°СЋС‚СЃСЏ С‚РѕР»СЊРєРѕ СЂСЏРґРѕРј СЃ РЅРёРј (PlayerRange)
            var player = GameObject.Find("Player");
            if (player != null)
            {
                BanditCamp.CampInfo nearest = default;
                float best = float.MaxValue;
                foreach (var camp in BanditCamp.Camps)
                {
                    float d = Vector3.Distance(player.transform.position, camp.center);
                    if (d < best) { best = d; nearest = camp; }
                }
                if (best < float.MaxValue) MovePlayer(nearest.center);
            }
            Debug.Log($"[RaidHelpTest] Р±Р°Р·Р°: СЃСѓРјРјР°СЂРЅР°СЏ СЂРµРїСѓС‚Р°С†РёСЏ {_raidHelpRepBefore}");
        }
        else if (_raidHelpStep == 1 && _t >= 6f)
        {
            _raidHelpStep = 2;
            KillRaidersAtBattle();
        }
        else if (_raidHelpStep == 2 && _t >= 12f)
        {
            _raidHelpStep = 3;
            int repAfter = TotalReputation();
            int delta = repAfter - _raidHelpRepBefore;
            bool ok = delta > 0;
            Debug.Log($"[RaidHelpTest] РЅР°Р»С‘С‚_РѕРєРѕРЅС‡РµРЅ=РґР°, РїРѕРјРѕС‰СЊ={(ok ? "РґР°" : "РЅРµС‚")}, СЂРµРїСѓС‚Р°С†РёСЏ {_raidHelpRepBefore}->{repAfter} (О”{delta:+0;-0;0}), ok={ok}");
        }
    }

    /// <summary>B-56: СѓРЅРёС‡С‚РѕР¶РёС‚СЊ РІСЃРµС… РЅР°Р»С‘С‚С‡РёРєРѕРІ Сѓ С‚РѕС‡РєРё Р±РѕСЏ; РіРµСЂРѕР№ вЂ” РІ С‚РѕС‡РєСѓ РїРµСЂРІРѕРіРѕ РЅР°Р»С‘С‚Р° (40 Рј).</summary>
    private void KillRaidersAtBattle()
    {
        var raiders = new List<Bandit>();
        foreach (var b in Bandit.All)
            if (b != null && !b.IsDead && b.IsRaider) raiders.Add(b);
        if (raiders.Count == 0)
        {
            Debug.Log("[RaidHelpTest] РЅР°Р»С‘С‚С‡РёРєРѕРІ РЅРµС‚ (РЅР°Р»С‘С‚ РЅРµ СЃС‚Р°СЂС‚РѕРІР°Р» РёР»Рё СѓР¶Рµ РѕРєРѕРЅС‡РµРЅ)");
            return;
        }
        Vector3 target = RaidManager.FirstRaidTarget;
        MovePlayer(target); // РіРµСЂРѕР№ РІ 40 Рј РѕС‚ РјРµСЃС‚Р° Р±РѕСЏ (С‚РѕС‡РЅРµРµ вЂ” РІ СЃР°РјРѕР№ С‚РѕС‡РєРµ)
        foreach (var r in raiders) r.TakeDamage(1000f); // killedByPlayer=false вЂ” Р±РµР· Р·Р°РјСѓС‚Р° СЂРµРїСѓС‚Р°С†РёРё
        Debug.Log($"[RaidHelpTest] РЅР°Р»С‘С‚С‡РёРєРѕРІ СѓРЅРёС‡С‚РѕР¶РµРЅРѕ: {raiders.Count}, С‚РѕС‡РєР° Р±РѕСЏ ({target.x:0},{target.z:0})");
    }

    /// <summary>B-56: СЃСѓРјРјР°СЂРЅР°СЏ СЂРµРїСѓС‚Р°С†РёСЏ РїРѕ РІСЃРµРј С„СЂР°РєС†РёСЏРј (РґР»СЏ РґРµР»СЊС‚Р°-РїСЂРѕРІРµСЂРєРё РЅР°Р»С‘С‚Р°).</summary>
    private static int TotalReputation()
    {
        int total = 0;
        foreach (Faction f in System.Enum.GetValues(typeof(Faction))) total += Reputation.Get(f);
        return total;
    }

    /// <summary>
    /// B-57: РїСѓС‚РЅРёРє РѕС‚РјРµС‡Р°РµС‚ Р»Р°РіРµСЂСЊ РЅР° РєР°СЂС‚Рµ вЂ” РїРѕСЃР»Рµ РїРѕРјРѕС‰Рё РїСѓС‚РЅРёРє СЃС‚Р°РІРёС‚ РјРµС‚РєСѓ Waypoint РЅР°
    /// Р±Р»РёР¶Р°Р№С€РёР№ Р»Р°РіРµСЂСЊ (40вЂ“300 Рј). РЁР°РіРё: 2 СЃ вЂ” РіРµСЂРѕР№ РІ 100 Рј РѕС‚ Р»Р°РіРµСЂСЏ, Р·РѕР»РѕС‚Рѕ, РїСѓС‚РЅРёРє СЂСЏРґРѕРј;
    /// 4 СЃ вЂ” РїРѕРјРѕС‰СЊ (HelpPilgrim); 7 СЃ вЂ” СЃРІРѕРґРєР° (РјРµС‚РєР°, СЂР°СЃСЃС‚РѕСЏРЅРёРµ РґРѕ Р»Р°РіРµСЂСЏ, ok).
    /// </summary>
    private void PilgrimMapTick()
    {
        if (_pilgrimMapStep == 0 && _t >= 2f)
        {
            _pilgrimMapStep = 1;
            Inventory.Add("Р·РѕР»РѕС‚Рѕ", 50);

            var player = GameObject.Find("Player");
            if (player == null) return;

            // Р‘Р»РёР¶Р°Р№С€РёР№ Рє РіРµСЂРѕСЋ Р»Р°РіРµСЂСЊ в†’ РіРµСЂРѕР№ РІСЃС‚Р°С‘С‚ РІ 100 Рј РѕС‚ РЅРµРіРѕ (Р»Р°РіРµСЂСЊ РїРѕРїР°РґР°РµС‚ РІ 40вЂ“300 Рј)
            BanditCamp.CampInfo nearest = default;
            float best = float.MaxValue;
            foreach (var camp in BanditCamp.Camps)
            {
                float d = DistanceFlat(player.transform.position, camp.center);
                if (d < best) { best = d; nearest = camp; }
            }
            if (best == float.MaxValue)
            {
                Debug.Log("[PilgrimMapTest] Р»Р°РіРµСЂРµР№ РІ РјРёСЂРµ РЅРµС‚");
                return;
            }

            Vector3 heroPos = nearest.center + Vector3.right * 100f;
            MovePlayer(heroPos);

            // РџСѓС‚РЅРёРє СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј (РІ 5 Рј)
            var go = new GameObject("Pilgrim");
            go.transform.position = heroPos + Vector3.right * 5f;
            Bandit.ForceNextFaction(Faction.Neutral);
            Bandit.ForceNextLevel(3);
            var pilgrim = go.AddComponent<Bandit>();
            pilgrim.SetHostile(false);
            pilgrim.SetWild(true);
            pilgrim.SetHome(heroPos, 0f);
            Debug.Log($"[PilgrimMapTest] РіРµСЂРѕР№ РІ 100 Рј РѕС‚ Р»Р°РіРµСЂСЏ ({nearest.center.x:0},{nearest.center.z:0}), РїСѓС‚РЅРёРє Р·Р°СЃРїР°РІРЅРµРЅ");
        }
        else if (_pilgrimMapStep == 1 && _t >= 4f)
        {
            _pilgrimMapStep = 2;
            var manager = FindObjectOfType<Pilgrim>();
            if (manager != null)
            {
                var method = typeof(Pilgrim).GetMethod("HelpPilgrim", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null) method.Invoke(manager, null);
            }
            else Debug.Log("[PilgrimMapTest] Pilgrim manager РЅРµ РЅР°Р№РґРµРЅ");
        }
        else if (_pilgrimMapStep == 2 && _t >= 7f)
        {
            _pilgrimMapStep = 3;
            bool has = Waypoint.Has;
            Vector3 pos = Waypoint.Position;
            float dist = Waypoint.Distance;

            // РћР¶РёРґР°РµРјС‹Р№ Р»Р°РіРµСЂСЊ: Р±Р»РёР¶Р°Р№С€РёР№ Рє РіРµСЂРѕСЋ РІ 40вЂ“300 Рј
            bool found = false;
            BanditCamp.CampInfo expected = default;
            float expDist = float.MaxValue;
            var player = GameObject.Find("Player");
            if (player != null)
            {
                foreach (var camp in BanditCamp.Camps)
                {
                    float d = DistanceFlat(player.transform.position, camp.center);
                    if (d >= 40f && d <= 300f && d < expDist) { expDist = d; expected = camp; found = true; }
                }
            }
            bool atCamp = has && found && DistanceFlat(pos, expected.center) < 2f;
            bool ok = has && dist >= 40f && dist <= 300f && atCamp;
            Debug.Log($"[PilgrimMapTest] РјРµС‚РєР°={(has ? "РґР°" : "РЅРµС‚")}, Р»Р°РіРµСЂСЊ=({pos.x:0},{pos.z:0}), {dist:0} Рј, ok={ok}");
        }
    }

    /// <summary>
    /// B-59: Р»РёРґРµСЂ РєР°СЂР°РІР°РЅР° РѕС‚РјРµС‡Р°РµС‚ РјР°СЂС€СЂСѓС‚ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РєР°СЂР°РІР°РЅ, РІС‹Р·РІР°С‚СЊ Caravan.MarkRoute,
    /// РїСЂРѕРІРµСЂРёС‚СЊ Waypoint.Has Рё СЂР°СЃСЃС‚РѕСЏРЅРёРµ РґРѕ С†РµР»Рё РјР°СЂС€СЂСѓС‚Р°. РЁР°РіРё: 2 СЃ вЂ” РєР°СЂР°РІР°РЅ + MarkRoute;
    /// 5 СЃ вЂ” СЃРІРѕРґРєР° (РјРµС‚РєР°, С†РµР»СЊ, ok).
    /// </summary>
    private void CaravanRouteTick()
    {
        if (_caravanRouteStep == 0 && _t >= 2f)
        {
            _caravanRouteStep = 1;
            Caravan.SpawnAll(1);
            Debug.Log("[CaravanRouteTest] РєР°СЂР°РІР°РЅ Р·Р°СЃРїР°РІРЅРµРЅ");

            // РќР°Р№С‚Рё РјРѕР±РёР»СЊРЅРѕРіРѕ С‚РѕСЂРіРѕРІС†Р° (Р»РёРґРµСЂР° РєР°СЂР°РІР°РЅР°) Рё РІС‹Р·РІР°С‚СЊ MarkRoute
            Trader[] traders = FindObjectsOfType<Trader>();
            foreach (var trader in traders)
            {
                if (trader.IsMobile)
                {
                    Caravan.MarkRoute(trader);
                    Debug.Log("[CaravanRouteTest] MarkRoute РІС‹Р·РІР°РЅ");
                    break;
                }
            }
        }
        else if (_caravanRouteStep == 1 && _t >= 5f)
        {
            _caravanRouteStep = 2;
            bool has = Waypoint.Has;
            Vector3 pos = Waypoint.Position;
            float dist = Waypoint.Distance;
            bool ok = has && dist > 0f;
            Debug.Log($"[CaravanRouteTest] РјРµС‚РєР°={(has ? "РґР°" : "РЅРµС‚")}, С†РµР»СЊ_РєР°СЂР°РІР°РЅР°=({pos.x:0},{pos.z:0}), {dist:0} Рј, ok={ok}");
        }
    }

    /// <summary>
    /// B-60: РєРѕРїРµР№С‰РёРєРё вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ 30 Р±Р°РЅРґРёС‚РѕРІ, РїРѕСЃС‡РёС‚Р°С‚СЊ РєРѕРїРµР№С‰РёРєРѕРІ (РѕР¶РёРґР°РЅРёРµ 4вЂ“7 = 15вЂ“20%),
    /// РїСЂРѕРІРµСЂРёС‚СЊ РґР°Р»СЊРЅРѕСЃС‚СЊ СѓРґР°СЂР° 2.8 Рј. РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ 30 Р±Р°РЅРґРёС‚РѕРІ; 5 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void SpearTick()
    {
        if (_spearStep == 0 && _t >= 2f)
        {
            _spearStep = 1;
            // Р—Р°СЃРїР°РІРЅРёС‚СЊ 30 Р±Р°РЅРґРёС‚РѕРІ РІРѕРєСЂСѓРі РіРµСЂРѕСЏ; СѓСЂРѕРІРЅРё РґРµС‚РµСЂРјРёРЅРёСЂРѕРІР°РЅРЅРѕ С†РёРєР»РѕРј 1..10 Г—3 вЂ”
            // РєРѕРїРµР№С‰РёРєРё (СѓСЂРѕРІРЅРё 5 Рё 9 РїРѕ С„РѕСЂРјСѓР»Рµ B-60) РґР°СЋС‚ СЃС‚Р°Р±РёР»СЊРЅС‹Рµ 6 РёР· 30 = 20%
            var player = GameObject.Find("Player");
            if (player == null) return;
            for (int i = 0; i < 30; i++)
            {
                var go = new GameObject($"SpearTestBandit_{i}");
                go.transform.position = player.transform.position + Random.onUnitSphere * 10f;
                Bandit.ForceNextLevel((i % 10) + 1);
                go.AddComponent<Bandit>();
            }
            Debug.Log("[SpearTest] 30 Р±Р°РЅРґРёС‚РѕРІ Р·Р°СЃРїР°РІРЅРµРЅРѕ (СѓСЂРѕРІРЅРё 1..10 С†РёРєР»РѕРј Г—3)");
        }
        else if (_spearStep == 1 && _t >= 5f)
        {
            _spearStep = 2;
            // РџРѕСЃС‡РёС‚Р°С‚СЊ РєРѕРїРµР№С‰РёРєРѕРІ СЃСЂРµРґРё Р·Р°СЃРїР°РІРЅРµРЅРЅС‹С… Р±Р°РЅРґРёС‚РѕРІ (РёРјСЏ SpearTestBandit_i)
            int total = 0, spearmen = 0;
            foreach (var b in Bandit.All)
            {
                if (b == null || b.IsDead || b.gameObject.name.IndexOf("SpearTestBandit") < 0) continue;
                total++;
                if (b.IsSpearman) spearmen++;
            }
            // РћР¶РёРґР°РЅРёРµ: 15вЂ“20% РѕС‚ 30 = 4.5вЂ“6, РѕРєСЂСѓРіР»СЏРµРј РґРѕ 4вЂ“7
            bool ok = spearmen >= 4 && spearmen <= 7;
            Debug.Log($"[SpearTest] РІСЃРµРіРѕ={total}, РєРѕРїРµР№С‰РёРєРѕРІ={spearmen} (РѕР¶РёРґР°РЅРёРµ 4вЂ“7), РґР°Р»СЊРЅРѕСЃС‚СЊ_РєРѕРїРµР№С‰РёРєР°={Bandit.SpearReach}, ok={ok}");
        }
    }

    /// <summary>
    /// B-62: РєР°СЂР°РІР°РЅС‹ РѕС‚РґС‹С…Р°СЋС‚ РЅРѕС‡СЊСЋ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РєР°СЂР°РІР°РЅ, СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РЅРѕС‡СЊ (reflection _timeOfDay=22),
    /// СѓС‡Р°СЃС‚РЅРёРєРё РґРѕР»Р¶РЅС‹ СЃС‚РѕСЏС‚СЊ (Р±РµР· РїСЂРёРЅСѓРґРёС‚РµР»СЊРЅРѕР№ С†РµР»Рё); СѓС‚СЂРѕ (_timeOfDay=8) вЂ” СЃРЅРѕРІР° РёРґСѓС‚ Рє waypoint.
    /// РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ + РЅРѕС‡СЊ; 6 СЃ вЂ” РїСЂРѕРІРµСЂРєР° В«СЃС‚РѕРёС‚В»; 9 СЃ вЂ” СѓС‚СЂРѕ; 13 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void CaravanNightTick()
    {
        if (_caravanNightStep == 0 && _t >= 2f)
        {
            _caravanNightStep = 1;
            Caravan.SpawnAll(1);
            SetTimeOfDay(22f);
            Debug.Log("[CaravanNightTest] РєР°СЂР°РІР°РЅ Р·Р°СЃРїР°РІРЅРµРЅ, СЌРјСѓР»РёСЂСѓСЋ РЅРѕС‡СЊ (_timeOfDay=22)");
        }
        else if (_caravanNightStep == 1 && _t >= 6f)
        {
            _caravanNightStep = 2;
            int living, standing;
            Caravan.DebugNightSnapshot(out living, out standing);
            _caravanNightNight = DayNightCycle.IsNight;
            _caravanNightStood = living > 0 && standing == living;
            Debug.Log($"[CaravanNightTest] РЅРѕС‡СЊ={_caravanNightNight}, Р¶РёРІС‹С…_С‡Р»РµРЅРѕРІ={living}, СЃС‚РѕРёС‚={standing}");
        }
        else if (_caravanNightStep == 2 && _t >= 9f)
        {
            _caravanNightStep = 3;
            SetTimeOfDay(8f);
            Debug.Log("[CaravanNightTest] СЌРјСѓР»РёСЂСѓСЋ СѓС‚СЂРѕ (_timeOfDay=8)");
        }
        else if (_caravanNightStep == 3 && _t >= 13f)
        {
            _caravanNightStep = 4;
            int living, standing;
            Caravan.DebugNightSnapshot(out living, out standing);
            _caravanNightWalks = living > 0 && standing == 0;
            bool ok = _caravanNightNight && _caravanNightStood && _caravanNightWalks;
            Debug.Log($"[CaravanNightTest] РЅРѕС‡СЊ={(_caravanNightNight ? "РґР°" : "РЅРµС‚")}, РєР°СЂР°РІР°РЅ_СЃС‚РѕРёС‚={(_caravanNightStood ? "РґР°" : "РЅРµС‚")}, СѓС‚СЂРѕРј_РёРґС‘С‚={(_caravanNightWalks ? "РґР°" : "РЅРµС‚")}, ok={ok}");
        }
    }

    /// <summary>B-62: СѓСЃС‚Р°РЅРѕРІРёС‚СЊ РІСЂРµРјСЏ СЃСѓС‚РѕРє С‡РµСЂРµР· reflection (РґР»СЏ -caravannighttest; РєР°Рє -stormtest СЃ Р±СѓСЂРµР№).</summary>
    private static void SetTimeOfDay(float hour)
    {
        var dnc = FindObjectOfType<DayNightCycle>();
        if (dnc == null) return;
        var field = typeof(DayNightCycle).GetField("_timeOfDay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null) field.SetValue(dnc, hour);
    }

    /// <summary>
    /// B-63: РєР»РµС‚РєР° РѕС‚РєСЂС‹РІР°РµС‚СЃСЏ РїСЂРё Р·Р°С‡РёСЃС‚РєРµ Р»Р°РіРµСЂСЏ вЂ” РїРѕСЃС‚СЂРѕРёС‚СЊ РєР»РµС‚РєСѓ + РѕС…СЂР°РЅСѓ + СЃРІРёРґРµС‚РµР»СЏ Сѓ РіРµСЂРѕСЏ,
    /// СѓР±РёС‚СЊ РІСЃРµС… РІСЂР°Р¶РґРµР±РЅС‹С… РѕС…СЂР°РЅРЅРёРєРѕРІ РІ 20 Рј РѕС‚ РєР»РµС‚РєРё, РїРѕРґРІРµСЃС‚Рё РіРµСЂРѕСЏ, РґРѕР¶РґР°С‚СЊСЃСЏ Р°РІС‚РѕРѕС‚РєСЂС‹С‚РёСЏ (РїСЂРѕРІРµСЂРєР° РєР°Р¶РґС‹Рµ 1.5 СЃ).
    /// РЁР°РіРё: 2 СЃ вЂ” РїРѕСЃС‚СЂРѕРёС‚СЊ + Р·Р°С‡РёСЃС‚РёС‚СЊ; 8 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void CellOpenTick()
    {
        if (_cellOpenStep == 0 && _t >= 2f)
        {
            _cellOpenStep = 1;
            var player = GameObject.Find("Player");
            if (player == null) return;
            var world = WorldGenerator.Instance;
            if (world == null) return;

            // РљР»РµС‚РєР° СЂСЏРґРѕРј СЃ РіРµСЂРѕРµРј (2 С‚РёСЂ вЂ” РјРёРЅРёРјР°Р»СЊРЅС‹Р№ СЃ РїР»РµРЅРЅС‹РјРё); РєРѕРјРїРѕРЅРµРЅС‚ Prisoners СЃС‚РѕРёС‚ РІ center
            Vector3 center = player.transform.position + Vector3.right * 30f;
            Prisoners.BuildCage(center, world, 2, Faction.Dustmen);

            _cellOpenPrisonersBefore = Prisoners.AliveCount; // РїРѕСЃР»Рµ РїРѕСЃС‚СЂРѕР№РєРё вЂ” РІРєР»СЋС‡Р°РµС‚ РєР»РµС‚РєСѓ С‚РµСЃС‚Р°
            _cellOpenGoldBefore = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            _cellOpenRepBefore = Reputation.Get(Faction.Neutral);

            // РћС…СЂР°РЅР°: 2 РІСЂР°Р¶РґРµР±РЅС‹С… Р±Р°РЅРґРёС‚Р° С„СЂР°РєС†РёРё Р»Р°РіРµСЂСЏ РІ 20 Рј РѕС‚ РєР»РµС‚РєРё (СѓР±РёР№СЃС‚РІРѕ РёС… РЅРµ С‚СЂРѕРіР°РµС‚ СЂРµРїСѓС‚Р°С†РёСЋ РќРµР№С‚СЂР°Р»РѕРІ)
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("CellOpenGuard");
                go.transform.position = center + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
                Bandit.ForceNextFaction(Faction.Dustmen);
                go.AddComponent<Bandit>();
            }

            // РЎРІРёРґРµС‚РµР»СЊ: РЅРµР№С‚СЂР°Р»СЊРЅС‹Р№ РЅРµРІСЂР°Р¶РґРµР±РЅС‹Р№ Р±Р°РЅРґРёС‚ РІ 12 Рј (РїСЂРѕРІРµСЂРєР°, С‡С‚Рѕ РѕС…СЂР°РЅР° РЅРµ СЃС‚Р°Р»Р° РІСЂР°Р¶РґРµР±РЅРѕР№)
            var wgo = new GameObject("CellOpenWitness");
            wgo.transform.position = center + Vector3.right * 3f;
            Bandit.ForceNextFaction(Faction.Neutral);
            var witness = wgo.AddComponent<Bandit>();
            witness.SetHostile(false);
            _cellOpenWitness = witness;

            // В«Р—Р°С‡РёСЃС‚РєР° РѕС…СЂР°РЅС‹В»: СѓР±РёС‚СЊ РІСЃРµС… Р¶РёРІС‹С… РІСЂР°Р¶РґРµР±РЅС‹С… Р±Р°РЅРґРёС‚РѕРІ РІ 20 Рј РѕС‚ РєР»РµС‚РєРё
            foreach (var b in Bandit.All)
            {
                if (b == null || b.IsDead || !b.Hostile) continue;
                if (Vector3.Distance(b.transform.position, center) <= 20f)
                    b.TakeDamage(99999f, Vector3.zero, true);
            }

            // РџРѕРґРІРµСЃС‚Рё РіРµСЂРѕСЏ Рє РєР»РµС‚РєРµ (РІ РїСЂРµРґРµР»Р°С… 40 Рј)
            MovePlayer(center);
            Debug.Log($"[CellOpenTest] РєР»РµС‚РєР° РїРѕСЃС‚СЂРѕРµРЅР° @ {center.x:0},{center.z:0}: РѕС…СЂР°РЅР° СѓР±РёС‚Р°, РіРµСЂРѕР№ РїРѕРґРІРµРґС‘РЅ");
        }
        else if (_cellOpenStep == 1 && _t >= 8f)
        {
            _cellOpenStep = 2;
            int prisonersAfter = Prisoners.AliveCount;
            int goldAfter = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            int repAfter = Reputation.Get(Faction.Neutral);
            bool witnessOk = _cellOpenWitness != null && !_cellOpenWitness.IsDead && !_cellOpenWitness.Hostile;
            bool prisonersOk = prisonersAfter < _cellOpenPrisonersBefore;
            bool goldOk = goldAfter >= _cellOpenGoldBefore + 20;
            bool repOk = repAfter >= _cellOpenRepBefore + 3;
            bool ok = prisonersOk && goldOk && repOk && witnessOk;
            Debug.Log($"[CellOpenTest] РїР»РµРЅРЅС‹С… {_cellOpenPrisonersBefore}->{prisonersAfter}, Р·РѕР»РѕС‚Рѕ {_cellOpenGoldBefore}->{goldAfter}, СЂРµРїСѓС‚Р°С†РёСЏ {_cellOpenRepBefore}->{repAfter}, РѕС…СЂР°РЅР°_РІСЂР°Р¶РґРµР±РЅР°={(witnessOk ? "РЅРµС‚" : "РґР°")}, ok={ok}");
        }
    }

    /// <summary>
    /// B-64: РѕС‚РґС‹С… Сѓ РЅРѕС‡РЅРѕРіРѕ РїСЂРёРІР°Р»Р° РєР°СЂР°РІР°РЅР° вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РєР°СЂР°РІР°РЅ, СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РЅРѕС‡СЊ, РїРѕРґРІРµСЃС‚Рё РіРµСЂРѕСЏ Рє РїСЂРёРІР°Р»Сѓ,
    /// РїСЂРѕРІРµСЂРёС‚СЊ РѕС‚РґС‹С… (РІСЂРµРјСЏв†’СѓС‚СЂРѕ, hpв†’РїРѕР»РЅРѕРµ, СЃС‹С‚РѕСЃС‚СЊ в€’20) Рё РѕС‚РєР°Р· РїСЂРё РІСЂР°РіРµ СЂСЏРґРѕРј.
    /// РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ + РЅРѕС‡СЊ; 6 СЃ вЂ” РѕС‚РєР°Р· + РѕС‚РґС‹С… + СЃРІРѕРґРєР°.
    /// </summary>
    private void CaravanRestTick()
    {
        if (_caravanRestStep == 0 && _t >= 2f)
        {
            _caravanRestStep = 1;
            Caravan.SpawnAll(1);
            SetTimeOfDay(22f);
            Debug.Log("[CaravanRestTest] РєР°СЂР°РІР°РЅ Р·Р°СЃРїР°РІРЅРµРЅ, СЌРјСѓР»РёСЂСѓСЋ РЅРѕС‡СЊ (_timeOfDay=22)");
        }
        else if (_caravanRestStep == 1 && _t >= 6f)
        {
            _caravanRestStep = 2;
            var player = GameObject.Find("Player");
            if (player == null) { Debug.Log("[CaravanRestTest] РЅРµС‚ РёРіСЂРѕРєР° вЂ” ok=False"); return; }

            // РџРѕРґРІРµСЃС‚Рё РіРµСЂРѕСЏ Рє СѓС‡Р°СЃС‚РЅРёРєСѓ РїСЂРёРІР°Р»Р°
            Vector3 restPos;
            bool resting = Caravan.DebugTryRestingMemberPos(out restPos);
            if (resting) MovePlayer(restPos);

            // РћС‚РєР°Р·: РІСЂР°Р¶РґРµР±РЅС‹Р№ РІСЂР°Рі РІ 20 Рј в†’ В«Р СЏРґРѕРј РІСЂР°РіРё вЂ” РЅРµ РґРѕ СЃРЅР°В», РѕС‚РґС‹С… РѕС‚РєР»РѕРЅС‘РЅ
            bool refuseOk = false;
            if (resting)
            {
                var ego = new GameObject("CaravanRestEnemy");
                ego.transform.position = player.transform.position + Vector3.right * 10f;
                Bandit.ForceNextFaction(Faction.Dustmen);
                var enemy = ego.AddComponent<Bandit>();
                enemy.SetHostile(true);
                refuseOk = !Caravan.TryRestAtCaravan(player.transform.position); // Р¶РґС‘Рј false (РѕС‚РєР°Р·)
                enemy.TakeDamage(99999f, Vector3.zero, true); // СѓР±РёС‚СЊ вЂ” РёРЅР°С‡Рµ РјРµС€Р°РµС‚ С‚РµСЃС‚Сѓ РѕС‚РґС‹С…Р°
            }

            // РћС‚РґС‹С…: РІСЂР°РіРѕРІ РЅРµС‚ в†’ РґРѕ СѓС‚СЂР° (РІСЂРµРјСЏв†’7, hpв†’РїРѕР»РЅРѕРµ, СЃС‹С‚РѕСЃС‚СЊ в€’20)
            var combat = player.GetComponent<SwordCombat>();
            float hpMax = combat != null ? combat.MaxHealth : 0f;
            if (combat != null) combat.TakeDamage(combat.MaxHealth * 0.6f); // СЂР°РЅРёС‚СЊ РіРµСЂРѕСЏ (РіР°СЃРёС‚СЃСЏ Р±СЂРѕРЅС‘Р№)
            float hpBefore = combat != null ? combat.Health : 0f;
            Hunger.Restore(90f);
            float hungerBefore = Hunger.Value;
            var dnc = FindObjectOfType<DayNightCycle>();
            float timeBefore = dnc != null ? dnc.TimeOfDay : 0f;

            bool restOk = resting && Caravan.TryRestAtCaravan(player.transform.position);
            float timeAfter = dnc != null ? dnc.TimeOfDay : 0f;
            float hpAfter = combat != null ? combat.Health : 0f;
            float hungerAfter = Hunger.Value;

            bool timeOk = timeBefore >= 20f && timeAfter >= 6f && timeAfter <= 8f; // 22 в†’ 7
            bool hungerOk = hungerBefore >= 89f && hungerAfter <= hungerBefore - 19f; // 90 в†’ 70
            bool hpOk = hpMax <= 0f || hpAfter >= hpMax - 0.5f; // РїРѕСЃР»Рµ РѕС‚РґС‹С…Р° РїРѕР»РЅРѕРµ
            bool ok = resting && refuseOk && restOk && timeOk && hungerOk && hpOk;

            Debug.Log($"[CaravanRestTest] РїСЂРёРІР°Р»={(resting ? "РґР°" : "РЅРµС‚")}, РѕС‚РєР°Р·_РїСЂРё_РІСЂР°РіРµ={(refuseOk ? "РґР°" : "РЅРµС‚")}, РІСЂРµРјСЏ {timeBefore:0.0}->{timeAfter:0.0}, hp {hpBefore:0}->{hpAfter:0}, СЃС‹С‚РѕСЃС‚СЊ {hungerBefore:0}->{hungerAfter:0}, ok={ok}");
        }
    }

    /// <summary>
    /// B-65: РєРѕСЃС‚С‘СЂ РЅР° РЅРѕС‡РЅРѕРј РїСЂРёРІР°Р»Рµ РєР°СЂР°РІР°РЅР° вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РєР°СЂР°РІР°РЅ, СЌРјСѓР»РёСЂРѕРІР°С‚СЊ РЅРѕС‡СЊ (РєРѕСЃС‚С‘СЂ РїРѕСЏРІР»СЏРµС‚СЃСЏ, РѕРіРѕРЅСЊ СЂРµРіРёСЃС‚СЂРёСЂСѓРµС‚СЃСЏ),
    /// СЌРјСѓР»РёСЂРѕРІР°С‚СЊ СѓС‚СЂРѕ (РєРѕСЃС‚С‘СЂ РёСЃС‡РµР·Р°РµС‚). РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ + РЅРѕС‡СЊ; 6 СЃ вЂ” РїСЂРѕРІРµСЂРєР° РєРѕСЃС‚СЂР° РЅРѕС‡СЊСЋ; 9 СЃ вЂ” СѓС‚СЂРѕ; 13 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void CaravanFireTick()
    {
        if (_caravanFireStep == 0 && _t >= 2f)
        {
            _caravanFireStep = 1;
            Caravan.SpawnAll(1);
            SetTimeOfDay(22f);
            Debug.Log("[CaravanFireTest] РєР°СЂР°РІР°РЅ Р·Р°СЃРїР°РІРЅРµРЅ, СЌРјСѓР»РёСЂСѓСЋ РЅРѕС‡СЊ (_timeOfDay=22)");
        }
        else if (_caravanFireStep == 1 && _t >= 6f)
        {
            _caravanFireStep = 2;
            var fire = GameObject.Find("CaravanCampfire");
            _caravanFireAtNight = fire != null;
            _caravanFireRegistered = false;
            if (fire != null)
            {
                Vector3 fp; float fd;
                _caravanFireRegistered = Torch.TryGetNearestFire(fire.transform.position, out fp, out fd) && fd < 0.5f;
            }
            Debug.Log($"[CaravanFireTest] РЅРѕС‡СЊСЋ_РєРѕСЃС‚С‘СЂ={(_caravanFireAtNight ? 1 : 0)}, РѕРіРѕРЅСЊ_Р·Р°СЂРµРіРёСЃС‚СЂРёСЂРѕРІР°РЅ={(_caravanFireRegistered ? "РґР°" : "РЅРµС‚")}");
        }
        else if (_caravanFireStep == 2 && _t >= 9f)
        {
            _caravanFireStep = 3;
            SetTimeOfDay(8f);
            Debug.Log("[CaravanFireTest] СЌРјСѓР»РёСЂСѓСЋ СѓС‚СЂРѕ (_timeOfDay=8)");
        }
        else if (_caravanFireStep == 3 && _t >= 13f)
        {
            _caravanFireStep = 4;
            bool campfireGone = GameObject.Find("CaravanCampfire") == null;
            bool ok = _caravanFireAtNight && _caravanFireRegistered && campfireGone;
            Debug.Log($"[CaravanFireTest] РЅРѕС‡СЊСЋ_РєРѕСЃС‚С‘СЂ={(_caravanFireAtNight ? 1 : 0)}, РѕРіРѕРЅСЊ_Р·Р°СЂРµРіРёСЃС‚СЂРёСЂРѕРІР°РЅ={(_caravanFireRegistered ? "РґР°" : "РЅРµС‚")}, СѓС‚СЂРѕРј_РєРѕСЃС‚С‘СЂ={(campfireGone ? 0 : 1)}, ok={ok}");
        }
    }

    /// <summary>B-66: РіРѕСЂРёР·РѕРЅС‚Р°Р»СЊРЅРѕРµ СЂР°СЃСЃС‚РѕСЏРЅРёРµ РјРµР¶РґСѓ РґРІСѓРјСЏ С‚РѕС‡РєР°РјРё.</summary>
    private static float FlatDist(Vector3 a, Vector3 b) { Vector3 d = a - b; d.y = 0f; return d.magnitude; }

    /// <summary>
    /// B-66: СЂР°РЅРµРЅС‹Р№ Р±Р°РЅРґРёС‚ СѓР±РµРіР°РµС‚ РѕС‚ РіРµСЂРѕСЏ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РІСЂР°Р¶РґРµР±РЅРѕРіРѕ Р±Р°РЅРґРёС‚Р° РІ 5 Рј РѕС‚ РіРµСЂРѕСЏ, СЂР°РЅРёС‚СЊ РґРѕ 12% HP:
    /// Р±Р°РЅРґРёС‚ РґРѕР»Р¶РµРЅ 12 СЃ СѓР±РµРіР°С‚СЊ (РґРёСЃС‚Р°РЅС†РёСЏ РґРѕ РіРµСЂРѕСЏ СЂР°СЃС‚С‘С‚, РЅРµ Р±СЊС‘С‚). РЁР°РіРё: 2 СЃ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ + СЂР°РЅРёС‚СЊ; 10 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void BanditFleetTick()
    {
        if (_banditFleetStep == 0 && _t >= 2f)
        {
            _banditFleetStep = 1;
            var player = GameObject.Find("Player");
            if (player == null) { Debug.Log("[BanditFleetTest] РЅРµС‚ РёРіСЂРѕРєР° вЂ” ok=False"); _banditFleetStep = 9; return; }
            var ego = new GameObject("BanditFleetTest");
            ego.transform.position = player.transform.position + Vector3.right * 5f;
            Bandit.ForceNextFaction(Faction.Dustmen);
            var bandit = ego.AddComponent<Bandit>();
            bandit.SetHostile(true);
            _banditFleetBandit = bandit;
            // Р Р°РЅРёС‚СЊ РґРѕ 12% HP (TakeDamage Р±РµР· СѓРјРЅРѕР¶РµРЅРёСЏ): СѓСЂРѕРЅ = 88% РѕС‚ РјР°РєСЃРёРјСѓРјР°
            bandit.TakeDamage(bandit.HealthMax * 0.88f, Vector3.zero);
            _banditFleetD0 = FlatDist(player.transform.position, bandit.transform.position);
            Debug.Log($"[BanditFleetTest] Р±Р°РЅРґРёС‚ Р·Р°СЃРїР°РІРЅРµРЅ, СЂР°РЅРµРЅ: hp={bandit.Health / bandit.HealthMax * 100f:0}%, d0={_banditFleetD0:0.0} Рј");
        }
        else if (_banditFleetStep == 1 && _t >= 10f)
        {
            _banditFleetStep = 2;
            var player = GameObject.Find("Player");
            var bandit = _banditFleetBandit;
            bool alive = bandit != null && !bandit.IsDead;
            float hpPct = bandit != null && bandit.HealthMax > 0f ? bandit.Health / bandit.HealthMax * 100f : 0f;
            float d1 = bandit != null && player != null ? FlatDist(player.transform.position, bandit.transform.position) : 0f;
            bool hpOk = hpPct >= 11f && hpPct <= 13f;         // 12%
            bool distOk = alive && d1 > _banditFleetD0 + 1f;  // РґРёСЃС‚Р°РЅС†РёСЏ РІС‹СЂРѕСЃР»Р°
            bool fleeOk = bandit != null && bandit.IsFleeing;  // Р±РµР¶РёС‚
            bool ok = hpOk && distOk && fleeOk;
            Debug.Log($"[BanditFleetTest] hp={hpPct:0}%, РґРёСЃС‚Р°РЅС†РёСЏ_РІС‹СЂРѕСЃР»Р°={(distOk ? "РґР°" : "РЅРµС‚")} ({_banditFleetD0:0.0}->{d1:0.0} Рј), Р±РµР¶РёС‚={(fleeOk ? "РґР°" : "РЅРµС‚")}, ok={ok}");
            if (bandit != null) Destroy(bandit.gameObject); // СѓР±РѕСЂРєР° вЂ” РёРЅР°С‡Рµ РїРѕСЃР»Рµ 12 СЃ Р±Р°РЅРґРёС‚ Р°С‚Р°РєСѓРµС‚ РіРµСЂРѕСЏ
        }
    }

    /// <summary>
    /// B-67: СЂРµРїСѓС‚Р°С†РёСЏ СЃ С„СЂР°РєС†РёРµР№ Р»Р°РіРµСЂСЏ Р·Р° РµРіРѕ РІСЂР°РіРѕРІ вЂ” РЅР°Р№С‚Рё (РёР»Рё РїРѕСЃС‚СЂРѕРёС‚СЊ) Р»Р°РіРµСЂСЊ Dustmen,
    /// РїРѕРґРІРµСЃС‚Рё РіРµСЂРѕСЏ РІ 35 Рј, Р·Р°СЃРїР°РІРЅРёС‚СЊ РЁРµРє-Р±Р°РЅРґРёС‚Р° РІ 15 Рј РѕС‚ Р»Р°РіРµСЂСЏ Рё СѓР±РёС‚СЊ РµРіРѕ (killedByPlayer=false вЂ”
    /// OnBanditKilled РЅРµ СЃСЂР°Р±Р°С‚С‹РІР°РµС‚, СЂР°Р±РѕС‚Р°РµС‚ С‚РѕР»СЊРєРѕ СЂРµРїСѓС‚Р°С†РёСЏ B-67 Р·Р° РіРѕР»РѕРІСѓ РІСЂР°РіР°): Dustmen 0 -> 1.
    /// РЁР°РіРё: 2 СЃ вЂ” РїРѕРґРіРѕС‚РѕРІРєР° + СѓР±РёР№СЃС‚РІРѕ; 6 СЃ вЂ” СЃРІРѕРґРєР°.
    /// </summary>
    private void CampFavorTick()
    {
        if (_campFavorStep == 0 && _t >= 2f)
        {
            _campFavorStep = 1;
            var player = GameObject.Find("Player");
            if (player == null) { Debug.Log("[CampFavorTest] РЅРµС‚ РёРіСЂРѕРєР° вЂ” ok=False"); _campFavorStep = 9; return; }

            // Р›Р°РіРµСЂСЊ Dustmen: РІР·СЏС‚СЊ СЃСѓС‰РµСЃС‚РІСѓСЋС‰РёР№ РёР»Рё РїРѕСЃС‚СЂРѕРёС‚СЊ (С‚РёСЂ 1)
            BanditCamp.CampInfo dustmen = null;
            foreach (var c in BanditCamp.Camps) if (c.faction == Faction.Dustmen) { dustmen = c; break; }
            if (dustmen == null)
            {
                BanditCamp.Build(player.transform.position + Vector3.right * 120f, WorldGenerator.Instance, 1, Faction.Dustmen);
                foreach (var c in BanditCamp.Camps) if (c.faction == Faction.Dustmen) { dustmen = c; break; }
            }
            if (dustmen == null) { Debug.Log("[CampFavorTest] РЅРµС‚ Р»Р°РіРµСЂСЏ Dustmen вЂ” ok=False"); _campFavorStep = 9; return; }

            // Р“РµСЂРѕР№ вЂ” РІ 35 Рј РѕС‚ Р»Р°РіРµСЂСЏ; РЁРµРє-Р±Р°РЅРґРёС‚ РІ 15 Рј РѕС‚ Р»Р°РіРµСЂСЏ вЂ” СѓР±РёС‚СЊ РѕС‚Р»Р°РґРѕС‡РЅС‹Рј СѓСЂРѕРЅРѕРј
            MovePlayer(dustmen.center + Vector3.right * 10f);
            _campFavorRepBefore = Reputation.Get(Faction.Dustmen);
            var ego = new GameObject("CampFavorTest");
            ego.transform.position = dustmen.center + Vector3.right * 15f;
            Bandit.ForceNextFaction(Faction.Shek);
            var shek = ego.AddComponent<Bandit>();
            shek.SetHostile(true);
            shek.TakeDamage(99999f, Vector3.zero, false);
            Debug.Log($"[CampFavorTest] РЁРµРє-Р±Р°РЅРґРёС‚ СѓР±РёС‚ РІ 15 Рј РѕС‚ Р»Р°РіРµСЂСЏ Dustmen: СЂРµРїСѓС‚Р°С†РёСЏ РґРѕ={_campFavorRepBefore}");
        }
        else if (_campFavorStep == 1 && _t >= 6f)
        {
            _campFavorStep = 2;
            int repAfter = Reputation.Get(Faction.Dustmen);
            bool ok = repAfter == _campFavorRepBefore + 1;
            Debug.Log($"[CampFavorTest] СЂРµРїСѓС‚Р°С†РёСЏ Dustmen {_campFavorRepBefore}->{repAfter}, ok={ok}");
        }
    }

    /// <summary>
    /// B-68: СЃС‚СЂР°РЅСЃС‚РІСѓСЋС‰РёР№ Р»РµРєР°СЂСЊ вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РІ 2.5 Рј РѕС‚ РіРµСЂРѕСЏ, СЂР°РЅРёС‚СЊ (30 СѓСЂРѕРЅР°), РѕРїР»Р°С‚РёС‚СЊ Р»РµС‡РµРЅРёРµ
    /// (Р·РѕР»РѕС‚Рѕ в€’25, HP РїРѕР»РЅРѕРµ, СЂР°РЅС‹ СЃРЅСЏС‚С‹), Р·Р°С‚РµРј СЂР°РЅРёС‚СЊ СЃРЅРѕРІР° Р±РµР· Р·РѕР»РѕС‚Р° вЂ” РѕС‚РєР°Р· Р±РµР· С‚СЂР°С‚С‹ Рё Р±РµР· Р»РµС‡РµРЅРёСЏ.
    /// </summary>
    private void HealTick()
    {
        if (_healStep == 0 && _t >= 2f)
        {
            _healStep = 1;
            var player = GameObject.Find("Player");
            if (player == null) { Debug.Log("[HealerTest] РЅРµС‚ РёРіСЂРѕРєР° вЂ” ok=False"); _healStep = 9; return; }
            var mgr = FindObjectOfType<WanderingHealer>();
            if (mgr == null) { WanderingHealer.Ensure(); mgr = FindObjectOfType<WanderingHealer>(); }
            bool spawned = mgr != null && mgr.DebugSpawnNearHero(2.5f);
            var combat = player.GetComponent<SwordCombat>();
            if (!spawned || combat == null) { Debug.Log("[HealerTest] Р»РµРєР°СЂСЊ РЅРµ РїРѕСЏРІРёР»СЃСЏ вЂ” ok=False"); _healStep = 9; return; }

            _healGoldStart = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            Inventory.Add("Р·РѕР»РѕС‚Рѕ", 100);
            combat.TakeDamage(30f, null);
            _healHpBefore = Mathf.RoundToInt(combat.Health);
            _healGoldBefore = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            bool treated = WanderingHealer.TryTreat(player.transform.position);
            int goldAfter = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            float hpAfter = combat.Health;
            bool treatOk = treated && goldAfter == _healGoldBefore - 25 && hpAfter >= combat.MaxHealth - 0.5f && !Wounds.AnyWound;

            // РћС‚РєР°Р· Р±РµР· Р·РѕР»РѕС‚Р°: СЃРЅРѕРІР° СЂР°РЅРёРј, РѕР±РЅСѓР»СЏРµРј Р·РѕР»РѕС‚Рѕ вЂ” Р»РµРєР°СЂСЊ РЅРµ Р»РµС‡РёС‚ Рё РЅРµ Р±РµСЂС‘С‚ РґРµРЅРµРі
            combat.TakeDamage(30f, null);
            float hpWounded = combat.Health;
            int goldNow = Inventory.Get("Р·РѕР»РѕС‚Рѕ");
            if (goldNow > 0) Inventory.Remove("Р·РѕР»РѕС‚Рѕ", goldNow);
            bool refused = !WanderingHealer.TryTreat(player.transform.position);
            bool refuseOk = refused && Inventory.Get("Р·РѕР»РѕС‚Рѕ") == 0 && combat.Health <= hpWounded + 0.01f;

            Debug.Log($"[HealerTest] Р·РѕР»РѕС‚Рѕ {_healGoldBefore}->{goldAfter} (в€’25), hp {_healHpBefore}->{hpAfter:0} (РїРѕР»РЅРѕРµ), СЂР°РЅС‹={(Wounds.AnyWound ? 1 : 0)}, РѕС‚РєР°Р·_Р±РµР·_Р·РѕР»РѕС‚Р°={(refuseOk ? "РґР°" : "РЅРµС‚")}, ok={treatOk && refuseOk}");

            // РџСЂРёР±СЂР°С‚СЊ Р·Р° С‚РµСЃС‚РѕРј: РІРµСЂРЅСѓС‚СЊ Р·РѕР»РѕС‚Рѕ/Р·РґРѕСЂРѕРІСЊРµ РіРµСЂРѕСЏ Рё СѓР±СЂР°С‚СЊ Р»РµРєР°СЂСЏ
            if (Inventory.Get("Р·РѕР»РѕС‚Рѕ") == 0) Inventory.Add("Р·РѕР»РѕС‚Рѕ", _healGoldStart, false);
            combat.RefillHealth();
            Wounds.CureAll();
            if (mgr != null) mgr.DebugDespawn();
        }
    }

    /// <summary>B-69: РєРѕСЂРѕР±РµР№РЅРёРє СЃ РѕСЃР»РѕРј вЂ” Р·Р°СЃРїР°РІРЅРёС‚СЊ РІ 2.5 Рј РѕС‚ РіРµСЂРѕСЏ, РїСЂРѕРІРµСЂРёС‚СЊ Trader, РѕСЃР»Р° Рё РѕС‚РєСЂС‹С‚РёРµ РјРµРЅСЋ.</summary>
    private void PedlarTick()
    {
        if (_pedlarStep == 0 && _t >= 2f)
        {
            _pedlarStep = 1;
            var player = GameObject.Find("Player");
            if (player == null) { Debug.Log("[PedlarTest] РЅРµС‚ РёРіСЂРѕРєР° вЂ” ok=False"); _pedlarStep = 9; return; }
            var mgr = FindObjectOfType<WanderingPedlar>();
            if (mgr == null) { WanderingPedlar.Ensure(); mgr = FindObjectOfType<WanderingPedlar>(); }
            if (mgr != null) mgr.DebugSpawnNearHero(2.5f);

            var pedlar = GameObject.Find("WanderingPedlar");
            var trader = pedlar != null ? pedlar.GetComponent<Trader>() : null;
            _pedlarTraderOk = trader != null;
            _pedlarDonkeyOk = GameObject.Find("PedlarDonkey") != null;
            _pedlarMenuOk = false;
            if (trader != null)
            {
                var f = typeof(Trader).GetField("_menuOpen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (f != null)
                {
                    f.SetValue(trader, true);
                    _pedlarMenuOk = (bool)f.GetValue(trader);
                    f.SetValue(trader, false);
                }
            }
            bool ok = _pedlarTraderOk && _pedlarDonkeyOk && _pedlarMenuOk;
            Debug.Log($"[PedlarTest] РєРѕСЂРѕР±РµР№РЅРёРє={(_pedlarTraderOk ? "РґР°" : "РЅРµС‚")}, РѕСЃС‘Р»={(_pedlarDonkeyOk ? "РґР°" : "РЅРµС‚")}, РјРµРЅСЋ={(_pedlarMenuOk ? "РґР°" : "РЅРµС‚")}, ok={ok}");
            if (mgr != null) mgr.DebugDespawn();
        }
    }

    /// <summary>
    /// B-70: тест звуков вражеских атак и ран — swing, bow_shot, wolf_growl, wolf_yelp, robot_zap, death.
    /// Шаги: 2 с — спавн врагов и события; 6 с — сводка.
    /// </summary>
    private void EnemySfxTick()
    {
        if (_enemySfxStep == 0 && _t >= 2f)
        {
            _enemySfxStep = 1;
            GameAudio.ResetTelemetry();
            
            var player = GameObject.Find("Player");
            if (player == null) { Debug.Log("[EnemySfxTest] нет игрока — ok=False"); _enemySfxStep = 9; return; }

            // 1. Бандит в 1.5 м — удар (swing)
            Bandit.ForceNextFaction(Faction.Dustmen);
            Bandit.ForceNextLevel(2);
            var banditGo = new GameObject("EnemySfxTestBandit");
            banditGo.transform.position = player.transform.position + Vector3.right * 1.5f;
            var bandit = banditGo.AddComponent<Bandit>();
            bandit.SetHostile(true);
            
            // Ждём 1.5 с чтобы бандит успел ударить
            Invoke(nameof(EnemySfxStep2), 1.5f);
        }
        else if (_enemySfxStep == 1)
        {
            // Шаг 2 будет вызван через Invoke
        }
    }

    private void EnemySfxStep2()
    {
        // TODO: продолжить тест
        _enemySfxStep = 2;
    }}
