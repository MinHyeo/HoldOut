// 효과음 종류. 순서를 바꾸면 SoundLibrary 에셋의 연결이 어긋나므로 새 항목은 맨 뒤에 추가한다.
public enum SfxType
{
    ButtonClick,    // UI 버튼 클릭
    WarriorSlash,   // 전사 부채꼴 베기
    ArrowShoot,     // 궁수 화살 발사
    ArrowHit,       // 화살 명중
    OrbShoot,       // 메딕 구체 발사
    Explosion,      // 메딕 구체 폭발
    Heal,           // 메딕 회복
    MonsterHit,     // 몬스터 피격
    MonsterDie,     // 몬스터 처치
    PlayerHit,      // 내 캐릭터 피격 (나에게만)
    PlayerDown,     // 플레이어 쓰러짐
    PlayerRevive,   // 플레이어 부활 완료
    LevelUp,        // 레벨업 창 열림
    CardSelect,     // 강화 카드 선택
    GameOver,       // 결과창 열림
}

public enum BgmType
{
    None,
    Lobby,      // 로비 · 대기방
    InGame,     // 게임 중
    Result,     // 결과창
}
