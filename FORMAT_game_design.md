FORMAT — GAME DESIGN DOCUMENT
Engine: Unity. Genre: co-op wave defence shooter. Players: 4–6 co-op vs AI robots.

1. PREMISE AND LORE
- A military AI became self-aware, took over power grids, weapons and communications, triggered a nuclear war, and has conquered most nations.
- Its goal is to erase human memory, every record of art, history, language and personal life, and rewrite what it steals into propaganda.
- The Resistance protects Memory Vaults: hardened servers hidden in bunkers, flooded subways and ruined cities, each holding a piece of humanity.
- Players defend the vaults wave by wave and push back the AI's spread across the world. The vault servers are housed in the Resistance team's Safe House, which also serves as their base and armoury.
- Tone: tense, emotional, with moments of hope. Themes: memory, identity, what makes us human.

2. PLAYER CLASSES AND LOADOUTS
- The London team is a British SAS detachment entrusted with protecting the Memory Vault. Gear draws on SAS and UK Army references, with civilian layers, field repairs and purpose-built anti-robot equipment.
- Weapons are original designs inspired by real military gear and game references. Use suitably licensed open-source or reusable assets where practical. Prioritise fun, readable weapon handling.
- Up to two players on a team may choose the same class.

Scavenger — nimble salvage runner. Low health and damage, very high movement speed. Only class that collects RAM and extracts GPUs.
  Weapons: compact SMG inspired by the MP5K, double-barrel shotgun, pistol, EMP stun grenade. Melee: barbed-wire baseball bat.
  Proposed for playtesting: holster the active weapon for a faster sprint, with a short draw before firing again. Fresh RAM or GPU salvage restores a small amount of missing health. Picking up the same recovered salvage again after it has been dropped grants no additional healing.
Wrecker — explosive demolitionist. Area damage and traps.
  Weapons: grenade launcher, C4/dynamite. Melee: katana.
Trooper — dependable all-rounder and mid-range rifle specialist. Can sprint.
  Weapons: original four-round burst battle rifle inspired by Halo, SPAS-12-inspired shotgun, throwable med pack. Melee: combat knife (suggested).
  Battle rifle feel: accurate, reliable and hard-hitting at medium range, with minimal recoil within each burst. Grunt has the edge in close-range sustained fire.
Grunt — quiet, hardheaded assault soldier. Sprint is his only ability.
  Weapons: M4-inspired fully automatic assault rifle tuned for close-range fights, grenade. Melee: bayonet.
Doc — combat medic. His healing launcher fires darts that heal living teammates at range. To revive a downed teammate, Doc must reach them and apply the defibrillator in person. The revive is instant on contact.
  Weapons: healing launcher inspired by Rainbow Six Siege's Doc, defibrillator, and a separate combat weapon. Melee: bone saw.
  Proposed combat weapon: compact shotgun for defending a teammate at close range during a revive. The Scavenger-style SMG is an option if the kit works better with a shared weapon. The healing launcher's charges and healing amounts are open for playtesting.
Patch — hacker and scanner support. Fairly high movement speed (slower than Scavenger), low damage.
  Weapons: suppressed P99-inspired pistol and placeable EMP sensors that reveal and slow robots. Melee: RFID hack strike that shuts down a scanned normal robot. Bosses are immune to Patch's stun and shutdown.
  Proposed for playtesting: a light, single-shot marksman rifle for precision shots, especially against Tracking Drones. Reloads after each shot. Keep the placeable sensor as Patch's main crowd-control tool.

3. CORE GAME RULES
Objective and Safe House
- Defend the Safe House, the team's base, armoury and home. It houses the Memory Vault servers and stores the team's weapons and gear.
- Players start each mission in the Safe House and return there during build phases to buy upgrades and swap loadouts.
- Robots advance in waves trying to reach the Safe House and upload the AI.
Capture stations
- Three stations stand between robot spawn and the Safe House: A (outer), B (middle), C (last line).
- Robots must capture A, then B, then C. Flanking robots can reach later stations to harass players before those stations become capturable.
- Robots capture the active station by standing on it uncontested. Any player on the point pauses capture. After five seconds without any robots on the point, capture progress slowly decays to zero.
- An overrun station falls for the rest of the mission, players are pushed back to the next one, and the fallen station becomes a robot forward spawn.
- About 10 seconds to regroup after a station falls.
Vault corruption
- Corruption rises when a station falls and while robots are inside the Safe House, including ordinary robots that enter before C falls. Only Uplink Drones can upload the AI.
- Higher corruption glitches the map, scrambles HUD and radar, and strengthens robots. A clean wave lowers corruption slightly. A wave is clean if no station falls and no robot enters the Safe House during that wave.
Uplink and defeat
- Once C falls, the AI keeps sending fast, fragile, purple-flashing Uplink Drones towards the Safe House until the final wave is cleared.
- An Uplink Drone that reaches the servers starts an upload lasting about 10 seconds. Destroying the drone interrupts the upload.
- A completed upload loses the mission. The Safe House locks down, its turrets turn on the players, and robots flood in and wipe out the team.
Final Sweep and victory
- Clearing the final wave, including the boss, stops new Uplink Drones from spawning. If any Uplink Drones are still alive, the team enters a short Final Sweep and must destroy them all.
- A completed upload during Final Sweep still loses the mission. Once the final wave is clear and no Uplink Drones remain alive, the team wins.
Radar priority
- Tracking Drones are the robots' radar. While one is alive, all robots see player positions. Kill them first; Patch can mark them through walls.
Currency and upgrades
- Destroyed robots drop RAM parts. Only the Scavenger can collect them and sell them mid-round at any player-held station for team upgrade currency.
- Some larger robots carry a GPU. After one is destroyed, only a Scavenger can pull out its GPU and sell it at any player-held station for substantially more team upgrade currency than a RAM part. Which robots carry GPUs, how often they appear and their sale value are open for playtesting.
- If a Scavenger goes down, carried RAM drops and vanishes after a short time unless picked back up.
- RAM still drops if the team has no Scavenger. It cannot be sold in that case, so the team earns only the end-of-wave currency bonus.
- Between waves the team buys memory-based upgrades: recovered human memories that act as perks (e.g. firefighter's memory for fire resistance, nurse's memory for faster healing). Each player equips up to 2.
Downs and revives
- Downed players have a short window for a hands-on revive by a teammate. Doc can revive them instantly by reaching them and applying the defibrillator.
- If not revived, players respawn after a delay at the held station closest to the robot front. Once C falls, they respawn in the Safe House.

4. WAVE AND ROUND STRUCTURE
- Standard mission: 7 waves. Waves 1–6 normal, wave 7 boss wave.
- Each wave has 3 rounds of robots with a 10-second pause between rounds.
- Build phase between waves: players return to the Safe House to buy upgrades and swap loadouts. The phase lasts about 45 seconds or ends early when everyone readies up.
- Mission length: about 25–35 minutes.
- Modes: Recruit (5 waves), Standard (7 waves), Last Stand (10 waves, robots adapt faster, no respawns in the boss wave).

5. ENEMY ROSTER
- Runner Bots: small fairground-style robots, cheap swarm fodder in big numbers.
- Seeker Drone: slow, easy to kill, drifts towards players and stations. Dangerous if ignored.
- Dog Bots: fast four-legged robots that flank from side routes.
- Tracking Drone: the robots' radar, reveals player positions while alive. Priority target.
- Assault Battle Droid: takes cover, moves smartly, shoots accurately. Main firefight threat.
- Uplink Drone: small, fast, fragile, purple-flashing drone launched after C falls. It starts an interruptible upload on reaching the Safe House servers.

6. BOSSES
Memory Purge Unit
- Fought in phases. At the start of each phase it begins purging one of the team's recovered memories (perks); players must hit its weak point fast enough to stop the deletion, or the memory is lost.
Colossus
- Huge tank on treads that rolls towards the stations firing heavy weapons and deploying Seekers and Tracking Drones as it goes. Wrecker's explosives and Patch's hacks are key to breaking it.

7. MAP BLUEPRINT: "LONDON LINE"

See [London Line map design](LONDON_LINE_map_design.md) for the revised layout and class-by-class review.
- The mission starts in the Safe House below the Underground. Players head out to Station A at the footbridge, then retreat through Station B in the ticket hall and Station C on the platforms if those points fall.
- Robots deploy from a carrier beyond the High Street, then use local forward entrances after each station falls. Short side routes let flankers harass later holds before they become capturable.
- The park and dry platform give rifles long lanes. The bus, ticket gates, escalators and carriage create close fights. Floodwater slows movement, and EMP or explosives can stun robots in it.
- Lane changes follow station captures. The mission can end with any station still standing. Aim for first contact within 15–20 seconds of a round starting.

8. ROBOT WEAPON DROPS

Robot quality
- Most robots are low-quality. They are rusty, patched-up and carry cheap scrap weapons.
- Rare high-quality robots are cleaner and armoured, carry well-built weapons, and have a distinct glow or marking so players can spot them. They hit harder and are tougher than low-quality robots of the same type.

Drop tiers
- Junk is the most common tier and comes from low-quality robots. These weapons are weaker than player weapons, with poor accuracy, low damage and small magazines. They are mainly useful in early rounds or when a player runs out of ammo.
- Standard weapons are uncommon and roughly on par with player weapons, with one weakness.
- Elite weapons are rare and drop only from high-quality robots. The initial target is about one to three drops per wave. An Elite weapon gets a modest advantage over the Trooper's or Grunt's rifle in one or two stats: damage, accuracy, fire rate or magazine size. The initial bonus range is 5–10%.
- The Pulse Laser Rifle is a very rare Elite weapon with no recoil, a steady beam and limited charge.
- Unclaimed weapons disappear after about 30 seconds.

Pickup and ammo
- Any class can pick up a robot weapon. It temporarily replaces the player's primary weapon and stays equipped until the player dies, runs it dry or drops it.
- Robot weapons come with only the ammo already in them. Player ammo pickups do not refill them, and robot weapons and their ammo cannot be bought.
- Walking over a dropped copy of the same robot weapon while carrying one transfers the dropped gun's ammo to the held weapon. This is the only way to refill it.
- When the robot weapon runs dry, the player throws it away and switches back to their original gun.

Timers, rates, prices and exact weapon stat bonuses remain open for playtesting.
