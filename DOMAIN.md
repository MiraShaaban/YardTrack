# Domain notes — RoRo terminal

## RoRo
- What it is: Roll-on/roll-off shipping. Cargo on wheels (cars, trucks, buses, machines) is driven onto the ship over ramps and driven off at the destination. Car carrier ships are called PCTC (Pure Car and Truck Carrier), with many decks like a floating car park.
- How it differs from container (LoLo) shipping: In LoLo (lift-on/lift-off), cargo is packed in containers and lifted by cranes. In RoRo nothing is lifted; the vehicle itself is driven on and off.

## A new car's journey
Factory → factory compound → truck or train → port terminal (origin) → ship → port terminal (destination) → sometimes processing (cleaning, accessories) → truck → dealer.
Logisoft's software works mostly in the terminal and ship part.

## Who is involved
- Manufacturer (OEM): builds the cars and usually pays for the shipping (the shipper).
- Ocean carrier: the shipping line that operates the vessel.
- Terminal operator: runs the port area; unloads, parks, stores, inspects and loads the cars.
- Consignee: whoever receives the cars at the destination (importer, distributor or dealer).

## Documents
- Bill of lading (3 functions): issued by the carrier. (1) receipt that the cargo was received, (2) evidence of the transport contract, (3) document of title: whoever holds it can claim the cargo.
- Manifest: the list of all cargo on one voyage.
- Voyage: one trip of a vessel, identified by vessel name + voyage number, with the list of ports it calls at.

## Words I still don't fully understand
- (add words from Logisoft's website here)

## VIN (Vehicle Identification Number)

### What it is
- A 17-character code that identifies one single vehicle, like a passport number for a car. The terminal uses it to track each car from ship to gate.

### The 17 positions
- 1–3: manufacturer and country (WMI = World Manufacturer Identifier)
- 4–8: vehicle description (model, body type, engine)
- 9: check digit
- 10: model year
- 11: plant where the car was built
- 12–17: serial number of that car

### Allowed characters
- Digits 0–9 and capital letters A–Z, except I, O and Q, because they look too much like 1 and 0.

### Check digit (position 9)
- What it is for: to catch most typing mistakes. If one character is typed wrong, the calculation usually no longer matches.
- How it is calculated:
  1. Turn each letter into a number using the table below; digits stay the same.
  2. Multiply each position by its weight: 8 7 6 5 4 3 2 10 0 9 8 7 6 5 4 3 2, and add everything up.
  3. Divide the total by 11. The remainder is the check digit; remainder 10 is written as X.
- Letter table:
  - A=1 B=2 C=3 D=4 E=5 F=6 G=7 H=8
  - J=1 K=2 L=3 M=4 N=5 P=7 R=9
  - S=2 T=3 U=4 V=5 W=6 X=7 Y=8 Z=9
- Limit: A and J both become 1 (B and K both 2, etc.), so swapping them is NOT caught. The check digit catches most mistakes, not all.
- Where it is required: North America (US and Canada).
- Where it is not required: Europe. Position 9 can be any allowed character there.

### My hand calculation
VIN: 11111111111111111
- Sum: every value is 1, so the sum is just the weights added up = 89
- Sum ÷ 11, remainder: 89 ÷ 11 = 8, remainder 1
- Position 9 is: 1
- Valid? Yes, because the remainder (1) matches position 9 (1)

### Open questions
- How does the terminal know whether a car needs the check digit? Who tells us?
- If someone types a VIN in lowercase, should we fix it or reject it? My answer and why: Fix it, by converting to uppercase. "abc" and "ABC" mean the same car, and rejecting it only slows down a yard worker typing on a handheld. But I would NOT "fix" I, O or Q into 1 or 0. That is guessing, and a wrong guess could point to a different car. Those must be rejected.


## A vehicle in the terminal

### Arriving and leaving
- Gate-in: the moment the car enters the terminal. Import: unloaded (discharged) from the ship. Export: arrives by truck or train through the gate.
- Gate-out: the moment the car leaves the terminal. Import: leaves by truck or train. Export: loaded onto the ship.
- "In the terminal" = gated in and not yet gated out.

### Why VIN is not unique forever
- The same car can come back later (returned, re-exported). So the rule is: the same VIN cannot be in the terminal twice AT THE SAME TIME. Old visits stay in the history.

### What we record for each vehicle
- VIN, make, model
- Voyage: which ship trip it came on or leaves on (vessel name + voyage number)
- Customer (consignee): who the car is for. Later this decides the storage price.
- Market: built for North America or not. Decides if the VIN check digit is required.
- Gate-in time, and gate-out time (empty while still in the terminal)

### Open questions
- In real life, is the market known from the manifest, or does someone type it? For now: chosen at check-in.
- Should gate times be stored in UTC or terminal local time? Billing counts local calendar days.
  → Answer (Step 3c): stored in UTC (+00:00). Shown in Asia/Beirut time on the pages; billing will convert to the local calendar date.