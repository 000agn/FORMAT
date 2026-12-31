using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

internal sealed class RamSalvage
{
    internal const int Capacity = 8;
    const int SalePrice = 10;
    const int MagazineCost = 3;
    const int ReloadCost = 2;
    const float Reach = 2.2f;

    readonly List<Transform> pickups = new();
    GameObject[] slots;
    readonly InputAction interact, alternate;
    readonly Transform trader, bench;
    readonly Transform view;
    readonly Transform player;
    readonly RaycastHit[] obstacles = new RaycastHit[8];
    int credits;
    internal bool AtBench { get; private set; }
    internal int Credits => credits;

    string fittingNotice;
    float noticeUntil;
    internal string FittingNotice => Time.unscaledTime < noticeUntil ? fittingNotice : null;

    internal void BuyOrEquip(RifleAttachments kit, int slot)
    {
        bool buying = !kit.Owns(slot);
        if (buying)
        {
            if (!AtBench || credits < RifleAttachments.Price(slot)) return;
            credits -= RifleAttachments.Price(slot);
            kit.Unlock(slot);
        }
        kit.Toggle(slot);
        string action = buying ? "Purchased and equipped" : kit.Has(slot) ? "Equipped" : "Removed";
        fittingNotice = $"{action}   ·   {RifleAttachments.Labels[slot].Split('/')[0].Trim()}";
        noticeUntil = Time.unscaledTime + 1.8f;
    }
    internal float PickupTime { get; private set; } = float.NegativeInfinity;
    internal int Count { get; private set; }
    internal string Prompt { get; private set; }
    internal int Limit { get; set; } = 6;
    internal string Balance => $"RAM  {Count}/{Limit}     {credits} credits";
    internal bool NearStash => trader && (trader.position - player.position).sqrMagnitude < 9f * 9f;

    internal RamSalvage(GruntController movement, Camera camera, OperatorUniform scavenger)
    {
        view = camera.transform;
        player = movement.transform;
        BindRack(scavenger);
        interact = movement.FindGameplayAction("Interact");
        alternate = movement.FindGameplayAction("AlternateInteract");
        var safeHouse = Object.FindAnyObjectByType<SafeHouseStronghold>();
        if (!safeHouse) return;

        var house = safeHouse.transform;
        trader = house.Find("RAM module tray");
        bench = house.Find("Armoury workshop/Weapons bench/Workbench top");
        var waves = Object.FindAnyObjectByType<LondonLineWaves>();
        if (!waves || !trader) return;

        var street = waves.transform;
        // Street-local positions on the forecourt, crossing and side approach.
        foreach (var position in new[] {
            new Vector3(-2, 0, 4), new Vector3(4, 0, 7), new Vector3(-7, 0, 9),
            new Vector3(1, -.12f, 16), new Vector3(-3, -.12f, 29), new Vector3(3, -.12f, 43),
            new Vector3(51, 0, 5), new Vector3(60, 0, -14.4f)
        })
        {
            var module = new GameObject("Salvage RAM").transform;
            module.SetParent(street, false);
            module.localPosition = position + Vector3.up * .12f;
            module.localRotation = Quaternion.Euler(0, 24, 0);
            var board = Object.Instantiate(trader, module, false);
            board.localPosition = Vector3.zero;
            board.localScale = new Vector3(.38f, .04f, .13f);
            var contacts = Object.Instantiate(house.Find("RAM gold contacts"), module, false);
            contacts.localPosition = new Vector3(0, .023f, -.05f);
            contacts.localScale = new Vector3(.36f, .01f, .025f);
            var light = Object.Instantiate(house.Find("Module lights"), module, false);
            light.localPosition = new Vector3(0, .025f, .018f);
            light.localScale = new Vector3(.32f, .012f, .035f);
            pickups.Add(module);
        }
    }

    internal void BindRack(OperatorUniform scavenger)
    {
        slots = scavenger.RamSlots;
        if (slots != null)
            SetCount(Count);
    }

    internal void Update(GruntRifle rifle, int limit, int ammoSpace)
    {
        Limit = limit;
        AtBench = false;
        Prompt = null;
        if (interact == null || alternate == null || slots == null) return;
        float nearest = Reach;
        Transform target = null;
        Consider(trader);
        Consider(bench);
        foreach (var pickup in pickups) Consider(pickup);
        if (!target) return;

        bool primary = interact.WasPressedThisFrame();
        bool secondary = alternate.WasPressedThisFrame();
        if (target == trader)
        {
            if (primary && Count > 0)
            {
                credits += Count * SalePrice;
                SetCount(0);
            }
            else if (secondary && credits >= SalePrice && ammoSpace >= 30)
            {
                credits -= SalePrice;
                rifle.SupplyAmmo(30);
            }
            Prompt = ammoSpace < 30 ? "[E] Sell all RAM   ·   Need space for 30 rounds" :
                $"[E] Sell all RAM · {SalePrice} credits each   [F] +30 reserve · {SalePrice} credits";
        }
        else if (target == bench)
        {
            if (primary && !rifle.ExtendedMagazine && Count >= MagazineCost)
            {
                rifle.ExtendedMagazine = true;
                SetCount(Count - MagazineCost);
            }
            else if (secondary && !rifle.FastReload && Count >= ReloadCost)
            {
                rifle.FastReload = true;
                SetCount(Count - ReloadCost);
            }
            string magazine = rifle.ExtendedMagazine ? "Magazine fitted" : $"[E] +10 magazine · {MagazineCost} RAM";
            string reload = rifle.FastReload ? "Quick reload fitted" : $"[F] −25% reload time · {ReloadCost} RAM";
            AtBench = true;
            Prompt = magazine + "   " + reload + "    [B] Customise Weapon";
        }
        else if (Count >= Limit)
            Prompt = "Pack full · Visit the Safe House";
        else if (primary)
        {
            PickupTime = Time.time;
            pickups.Remove(target);
            Object.Destroy(target.gameObject);
            SetCount(Count + 1);
            CombatAudio.Play(CombatAudio.Cue.Pickup, .25f);
        }
        else
            Prompt = "[E] Collect RAM";

        void Consider(Transform item)
        {
            if (!item) return;
            Vector3 point = item.position + Vector3.up * .09f;
            float distance = Vector3.Distance(view.position, point);
            if (distance >= nearest) return;
            // The first-person camera can sit just above the player's capsule.
            int hits = Physics.RaycastNonAlloc(view.position, point - view.position, obstacles,
                distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
                if (!obstacles[i].collider.transform.IsChildOf(player)) return;
            nearest = distance;
            target = item;
        }
    }

    void SetCount(int count)
    {
        Count = count;
        for (int i = 0; i < slots.Length; i++)
            slots[i].SetActive(i < count);
    }
}
