using UnityEngine;

public sealed partial class PlayerClassSelect
{
    private readonly int[] rifleStash = new int[2];
    private int pistolStash;
    private static readonly int[] QuickSlots = { 0,1,4,6 };

    private GruntRifle InventoryRifle => ArmoryChoice(0) == 0 ? grunt.rifle : trooper.rifle;
    private int PackOption => CurrentAppearance.Selection(6);
    private int AmmoLimit => PackOption switch { 2 or 3 => 135, 4 => 245, 1 or 5 or 6 or 7 => 210, _ => 180 };
    private int PackRamLimit => PackOption switch { 2 or 3 => 4, 4 => 8, _ => 6 };
    private int CarriedRounds => InventoryRifle.ReserveRounds + pistol.Reserve;
    private static Rect QuickGear(int i) => new(36+i%2*111, 458+i/2*62, 106, 56);
    private static Rect AmmoRow(int i) => new(MenuWidth-300, 458+i*44, 264, 41);
    private static Rect StoreButton(int i) { Rect r=AmmoRow(i); return new Rect(r.xMax-72,r.y+17,29,21); }
    private static Rect TakeButton(int i) { Rect r=AmmoRow(i); return new Rect(r.xMax-38,r.y+17,29,21); }

    private void TrimAmmoToPack()
    {
        int extra = Mathf.Max(0, CarriedRounds - AmmoLimit);
        int rifleExtra = Mathf.Min(extra, InventoryRifle.ReserveRounds);
        InventoryRifle.SupplyAmmo(-rifleExtra);
        rifleStash[ArmoryChoice(0)] += rifleExtra;
        int pistolExtra = extra - rifleExtra;
        pistol.Transfer(-pistolExtra);
        pistolStash += pistolExtra;
    }

    private void TransferReserve(int kind, bool take)
    {
        if (!salvage.NearStash) return;
        int amount = kind == 0 ? 30 : 12;
        int stash = kind == 0 ? rifleStash[ArmoryChoice(0)] : pistolStash;
        int reserve = kind == 0 ? InventoryRifle.ReserveRounds : pistol.Reserve;
        int count = take ? Mathf.Min(amount, stash, Mathf.Max(0, AmmoLimit - CarriedRounds)) : -Mathf.Min(amount, reserve);
        if (kind == 0)
        {
            rifleStash[ArmoryChoice(0)] -= count;
            InventoryRifle.SupplyAmmo(count);
        }
        else
        {
            pistolStash -= count;
            pistol.Transfer(count);
        }
    }

    private bool InventoryClick(Vector2 point)
    {
        for (int i=0; i<QuickSlots.Length; i++)
        {
            if (!QuickGear(i).Contains(point)) continue;
            OpenAppearance(true);
            appearanceSlot = QuickSlots[i];
            return true;
        }
        for (int i=0; i<2; i++)
        {
            if (StoreButton(i).Contains(point)) { TransferReserve(i, false); return true; }
            if (TakeButton(i).Contains(point)) { TransferReserve(i, true); return true; }
        }
        return false;
    }

    private void DrawInventory()
    {
        for (int i=0; i<QuickSlots.Length; i++)
        {
            Rect card = QuickGear(i);
            Paint(card, card.Contains(pointer) ? Line : Panel);
            GUI.DrawTexture(new Rect(card.center.x-21,card.center.y-21,42,42), slotIcons[QuickSlots[i]],ScaleMode.ScaleToFit);


        }
        float x = MenuWidth-300;
        Text(new Rect(x,411,264,25), "INVENTORY", menuLabel, Accent);
        Text(new Rect(x,435,264,22), $"{CarriedRounds}/{AmmoLimit} reserve  ·  RAM {salvage.Count}/{PackRamLimit}", menuText, Paper);
        for (int i=0; i<2; i++)
        {
            Rect row=AmmoRow(i);
            Paint(row,Panel);
            string name=i==0?"RIFLE  ·  KEY 1":"PISTOL  ·  KEY 2";
            int loaded=i==0?InventoryRifle.LoadedRounds:pistol.Loaded;
            int reserve=i==0?InventoryRifle.ReserveRounds:pistol.Reserve;
            int stored=i==0?rifleStash[ArmoryChoice(0)]:pistolStash;
            Text(new Rect(row.x+7,row.y,244,18),name,menuLabel,Soft);
            Text(new Rect(row.x+7,row.y+17,180,21),$"{loaded} loaded  /  {reserve}  ·  {stored} stored",menuText,Paper);
            if (salvage.NearStash) { Button(StoreButton(i),"−"); Button(TakeButton(i),"+"); }
        }
        Text(new Rect(x,548,264,27), salvage.NearStash ? "− Stow    + Take from Safe House" : "Ammo transfers at the Safe House", menuLabel, Soft);
    }
}
