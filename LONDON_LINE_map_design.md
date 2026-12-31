# London Line

Map design revision for Format. The surface-to-underground layout follows the supplied London Line sketch. The mission starts in the Safe House at the deep end. Players head out to defend Station A, then fall back through B and C as stations are captured.

```mermaid
flowchart TD
    Carrier[AI carrier at the far end of the High Street] --> Alley[Terrace alley]
    Carrier --> Street[High Street and bus cover]
    Carrier --> Park[Park and bandstand]
    Alley --> A[Station A · Footbridge]
    Street --> A
    Park --> A
    A --> Forecourt[Car park and station forecourt]
    Forecourt --> B[Station B · Ticket hall]
    B --> Escalators[Two working routes down the escalators]
    Escalators --> C[Station C · Platforms and flooded track]
    C --> Main[Main maintenance door]
    Main --> Safe[Safe House · Armoury and Memory Vault]
    Alley -. Limited flank .-> Forecourt
    Forecourt -. Staff stair .-> C
    C -. Service duct .-> Safe
    Safe -. Defender access to the active front .-> Rally[A, B or C rally exit]
```

## Routes and defence points

| Area | Revised layout | How it plays |
| --- | --- | --- |
| High Street, terraces and park | Keep three approaches to A. Use the wrecked bus and shuttered shopfronts on the street, the bandstand and broken walls in the park, and a terrace alley with one pass-through house. | The park gives rifles a long lane with cover breaks. The street has room for groups of robots and close fights around the bus. The alley gives Dog Bots and fast players a short flank. Side routes reconnect so defenders can reach downed teammates and drops. |
| A — footbridge | Keep the bridge as the main crossing and put the point on a widened landing with two pieces of cover. Add a narrow route under the road for small flanking robots and players. It rejoins at the forecourt and gives no direct route onto B's capture circle. | The bridge is worth holding, but one trap or firing position cannot cover every approach. The underpass gives Scavenger and Patch a way to intercept flankers or circle back. |
| Forecourt and B — ticket hall | Shorten the car park approach. Run a side route past the taxi stand and around the ticket office to the hall. Keep the ticket barriers, a wide gate for the main push, and a short staff stair from the forecourt to the platforms. | The ticket office gives cover for healing and revives. The barriers give traps and shotguns a useful close lane. The staff stair lets a limited flank reach C early. Players can rotate between the hall and the top of the stairs without going back through the car park. |
| C — platforms | Keep two usable escalator lanes, the derailed carriage, the flooded track and two short cross-passages. Run a dry platform route alongside the water. Give the carriage and platform pillars enough cover to break sightlines across the point. | Rifles can cover the dry approach. The carriage and cross-passages give close-range weapons and sensors work. EMP or explosives can stun robots in the flooded track. The dry route keeps the hold playable without either class. |
| Safe House | Open the main maintenance door into a short vestibule. Add a service duct that opens onto a lit side hallway visible from the central room. Place the Vault servers at the back with two firing positions looking onto the upload area. Place the armoury and fallback respawn in a recessed side bay, out of the direct entry lanes. | A few small robots can slip in through the duct before C falls and raise corruption. After C falls, the main doorway takes the main assault. Uplink Drones use the main approach and can vary their path around cover in the vestibule. Players can see and shoot an uploading drone from either side of the room. |

## Travel, retreats and wave pacing

- A, B and C remain sequential capture points. Flanks can reach later zones while an earlier station stands. They can harass defenders, but later points stay inactive until it is their turn.
- Treat the sketch's wave numbers as pacing notes. Early waves introduce the surface routes. Later waves increase pressure and vary the robot mix at whichever station the team still holds. A strong team can hold A into the boss wave. A team that loses A early has a full fight at B.
- At mission start and between waves, use short defender access routes between the Safe House and a covered exit behind the active station. A transition can stand in for the long walk on paper. Keep the build timer for upgrades and loadout swaps, and aim for the first fight within the existing 15–20 second target.
- When a station falls, use the regroup window for a marked retreat route to the next hold. Lower the bridge barricade or close the ticket-hall fire doors after players have cleared the boundary. Keep a way out for anyone still on the old side. Use local forward entrances for robots so sealed routes never block the next wave or split the team.
- Keep both sides of every point reachable. Avoid drops, one-way ledges and deep water where a player can go down beyond a teammate's reach. Keep weapon drops on accessible ground near where the robot fell, including on flooded routes.
- Once C falls, launch Uplink Drones from a visible tunnel opening by the lost platforms, with room for players to intercept before the servers. Once the final wave clears, stop new Uplink spawns and resolve the Final Sweep under the existing upload rules.

## Where the robots come from

Use an armoured AI carrier parked beyond the collapsed High Street. Players see its cargo doors open and robots march down into the street at the start of the mission. One visible vehicle explains the opening assault and leaves room for a larger deployment later in the campaign.

As each station falls, the robots establish a forward entrance there. After A, the next robots enter through a street-level service yard off the forecourt. After B, they enter from the ticket-hall service gate and push down the escalators. After C, they emerge from a track tunnel near the lost platforms. Give each entrance a warning light and a short muster lane before robots reach the fight. Once robots enter a playable area, defenders can engage them there.

Use the Memory Purge Unit for London Line's boss wave. It needs space to turn and readable weak-point sightlines at the bridge landing, ticket hall or platforms, depending on where the team is holding. If C has fallen, stage it in the service vestibule with a clear view from the Safe House. The full-size Colossus fits the street better and can have a separate map with continuous vehicle access.

## Class and weapon fit

| Class | Map opportunities |
| --- | --- |
| Scavenger | Sprint the terrace alley and platform cross-passages to collect RAM, then return to the held station to sell it. The SMG, double-barrel shotgun, pistol and bat have short fights around bus and carriage cover. The EMP grenade can buy time for a pickup or stun robots in the flooded track. |
| Wrecker | The grenade launcher can reach groups in the forecourt and below the escalators from cover. C4 or dynamite can hold the bus gap, ticket gate or either C approach. The dry platform gives the katana a way to close from behind pillars. |
| Trooper | The burst rifle gets the park, the bridge approaches and the dry platform. The SPAS-12 is useful around ticket barriers and the carriage. Sprint helps with lane changes, and throwable med packs can reach teammates behind the next piece of cover or across a narrow lane. The suggested knife has room in the same close lanes. |
| Grunt | The M4 has mid-range fights on the High Street, in the forecourt and across the ticket hall. Sprint lets Grunt reinforce a contested lane quickly. Grenades can reach clustered robots behind street or barrier cover, and the bayonet has a role around corners. |
| Doc | Give every hold a nearby revive position screened by solid cover. The defibrillator can get a teammate back into the fight quickly, while foot routes keep ordinary revives possible for any team. If the healing dart pistol is selected, keep clear lines across the hall and platforms for healing allies or slowing robots. The bone saw has close fights around the ticket office and vestibule. |
| Patch | Place sensors along the underpass, staff stair and cross-passages, where the team can act on a reveal or slow. Tracking Drones can take visible paths above the park and through openings above the hall and platforms, with enough cover for Patch's through-wall mark to matter. The suppressed P99 covers short side routes, and a corner near each sensor approach gives Patch a chance to close for an RFID hack strike. |

Junk guns can serve as emergency pickups in the street and ticket hall. Standard and Elite drops can land on any of the main routes where teammates have cover to grab them. Use a consistent marking on high-quality robots so players can recognise them across daylight, emergency lighting and corruption. The Pulse Laser Rifle has a clear lane in the park and along the dry platform, with pillars and vehicles that still break its sightline. Existing ammo and drop rules apply throughout.

## Open design calls

- **Uplinks between waves.** Should the build phase wait until any live Uplink Drone is destroyed, or can drones threaten the Safe House while players are shopping? The map assumes a fallback fight is possible once C falls. The phase rule still needs a decision.
- **Armoury upgrades.** Should weapons and class abilities have their own purchased upgrades, or should the armoury handle loadouts and upgrade effects come from the existing two-slot Memory perks?
- **Surface emphasis.** The plan leaves the High Street and park playable for as long as A holds, while placing the opening fight close to the bridge. A longer street battle would need a different travel and contact-time target.
