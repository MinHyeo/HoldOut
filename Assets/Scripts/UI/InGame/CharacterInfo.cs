using System.Collections.Generic;
using UnityEngine;

public class CharacterInfo : MonoBehaviour
{
    [SerializeField] private GameObject _slotPrefab;
    private Queue<CharacterInfoSlot> _spawned = new Queue<CharacterInfoSlot>();
    private readonly Dictionary<Character, CharacterInfoSlot> _actived = new();

    private void OnEnable()
    {
        // 클라이언트에서는 HUD가 열리는 시점에 다른 플레이어 캐릭터가 아직 스폰되지 않았을 수 있다.
        // 지금 있는 캐릭터로 슬롯을 만들고, 늦게 스폰되는 캐릭터는 이벤트로 추가한다.
        foreach (var character in Character.SpawnedCharacters)
        {
            AddSlot(character);
        }

        Character.OnCharacterSpawned += AddSlot;
        Character.OnCharacterDespawned += RemoveSlot;
    }

    private void OnDisable()
    {
        Character.OnCharacterSpawned -= AddSlot;
        Character.OnCharacterDespawned -= RemoveSlot;

        foreach (var slot in _actived.Values)
        {
            ReleaseSlot(slot);
        }
        _actived.Clear();
    }

    private void AddSlot(Character character)
    {
        if (character == null || _actived.ContainsKey(character))
            return;

        CharacterInfoSlot slot;
        if (_spawned.Count <= 0)
        {
            GameObject slotObject = Instantiate(_slotPrefab, transform);
            slot = slotObject.GetComponent<CharacterInfoSlot>();
        }
        else
        {
            slot = _spawned.Dequeue();
            slot.gameObject.SetActive(true);
        }

        // 클라이언트 번호 순서로 정렬해서 늦게 들어온 캐릭터도 항상 같은 자리에 표시
        int index = 0;
        foreach (var other in _actived.Keys)
        {
            if (other.OwnerClientId < character.OwnerClientId)
                index++;
        }
        slot.transform.SetSiblingIndex(index);

        _actived.Add(character, slot);
        slot.SetSlot(character);
    }

    // 접속이 끊긴 플레이어의 캐릭터는 슬롯을 치운다
    private void RemoveSlot(Character character)
    {
        if (_actived.Remove(character, out var slot))
        {
            ReleaseSlot(slot);
        }
    }

    private void ReleaseSlot(CharacterInfoSlot slot)
    {
        if (slot == null)
            return;

        slot.gameObject.SetActive(false);
        _spawned.Enqueue(slot);
    }
}
