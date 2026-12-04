# Round 36 matched connected evidence

Reviewed baseline source `328c273cf84b791b586c219e44b7731afb5535d6` and corrected product source `c98110c98e7915013a1c393df8c262c87fb6aa21`. Both runs used the same connected fixture. This is offline evidence, including the native-shaped mover output. The final exact gate binds the submitted documentation and product commits.

- Fixture SHA-256 `1b3a63b1c565c9d8d984d9436fabdfb7d4a37244eddf9f2a44bb9e25a96d1cd6`
- Harness reader SHA-256 `274f975d9d361c1c254eb0fe368e1960638ff0363983d073d8039a05c778159a`
- Installed approach reader SHA-256 `b3e711c2ee396d6adbfd57f4736f6651b752e6e46529578e89a1a4c4626c4f57`
- Baseline log SHA-256 `030ffed3ce537444ea645c58d7f8ee49918935ab0a0931c2745c27acbe237686`
- Corrected log SHA-256 `723c2814e40d2ff8108d17ce9f8f5a38f68569cf7c9335e27a22692db7d957aa`

## displaced plane long

**Baseline**

```text
FAIL R34/R35 displaced plane long, deliveries 2:0.149999/0 -> 0.1500006/0, observed shift 0.08110832/-0.0809999257, radial at full candidate 0.106334709, native plane dot -1.30206843E-07, selected radial 0, stop (0.15,0) y=0, debit 0.018 rules 1 Standard 1, counter 0->0, physical step 0->0, query origins 0,0/0,0, movement observations tick=1 origin=(0.15,0.15) raw=(0.231,0.069) installedDot=-1.30206843E-07 liveDot=0.0103337821 gap=0.106334709 queriedDot=1.4613657, actual raw 0.230908319/0/0.06900008 at 0.018 s, returned movement stop=0.1500006/0 mountMove=0->0.018;mountTime=0.018;mountStepMetres=0;mountStepTravelled=0;nativePrepared=True;round=1;physicalDelta=0.018->0.018;approvedTick=True; committed:replacement:first-tick(origin=(0.15,0.15);cursor=1;waypoint#1=(0.15,0)(end);segment=0.15000014;delta=0.018;shift=0.11462786;travel=0.15000014;snapped=True;stop=(0.15,0);stopX=0.1500006;stopY=0;stopZ=0;turnToTarget=44.96169;turnCapacity=97.11716;baseTurnCapacity=12.9599991;direction=(0.500668645,-0.499999553);interior;admitted=True);speed=9;approvedTick=0.018;grantedMetres=0.162;effects=complete;allowedTick=0.018;allowedMetres=0.162;tick=0.018
```

**Corrected**

```text
PASS R34/R35 displaced plane long, deliveries 2:0.149999/0 -> 0.1500006/0; 2:0.1498/0.15 -> 1.3908987/0.001091972, observed shift 0.1614232/-0.009649261, radial at full candidate 1.08861935, native plane dot 1.3607204, selected radial 1.24999976, stop (0.15,0.15) y=0, debit 0 rules 0 Standard 0, counter 0->0, physical step 0->0, query origins 0,0/0,0/0.1498,0.15, movement observations tick=1 origin=(0.15,0.15) raw=(0.231,0.069) installedDot=-1.30206843E-07 liveDot=0.0103337821 gap=0.106334709 queriedDot=1.4613657 | tick=2 origin=(0.15,0.15) raw=(0.311,0.14) installedDot=1.3607204 liveDot=1.3607204 gap=1.08861935 queriedDot=1.360972, actual raw , returned movement stop=0.1498/0.15 mountMove=first-tick-deferred;tick=0.018;allowedTick=0.018;allowedMetres=0.162;frameAllowance=0.018;deferred:awaiting-alternative-delivery(Delivered;requests=1);allowedTick=0.018;allowedMetres=0.162;tick=0.018 | stop=0.1498/0.15 mountMove=first-tick-refused;tick=0.018;allowedTick=0.018;allowedMetres=0.162;frameAllowance=0.018;refused:no-affordable-strike-position(first-tick(origin=(0.15,0.15);cursor=1;waypoint#1=(1.391,0.001)(end);segment=1.24999976;delta=0.018;shift=0.16171135;travel=0.16171135;snapped=False;stop=(0.311,0.14);stopX=0.3112232;stopY=0;stopZ=0.140350744;turnToTarget=3.420859;turnCapacity=12.9599991;baseTurnCapacity=12.9599991;direction=(0.9964396,-0.05956334);interior;admitted=False);interiorStopsTried=162;grant=27);allowedTick=0.018;allowedMetres=0.162;tick=0.018; refused:no-affordable-strike-position(first-tick(origin=(0.15,0.15);cursor=1;waypoint#1=(1.391,0.001)(end);segment=1.24999976;delta=0.018;shift=0.16171135;travel=0.16171135;snapped=False;stop=(0.311,0.14);stopX=0.3112232 [excerpt ends]
```

## interior source almost final plane

**Baseline**

```text
FAIL R34/R35 interior source almost final plane, deliveries 2:0.149999/0 -> 0.150000617/0, observed shift 0.00634000124/-0.0005987927, radial at full candidate 0.149527311, native plane dot -9.971749E-09, selected radial 0, stop (0.15,0) y=0, debit 0.001 rules 1 Standard 1, counter 0->0, physical step 0->0, query origins 0,0/0,0, movement observations source vertices 0.149999/0.1502/0.1506 source cursor=1 last=False snapped=False source final-plane dot=-2.21603682E-06 delivered cursor=1 last=True | tick=1 origin=(0.15,0.15) raw=(0.156,0.149) installedDot=-9.971749E-09 liveDot=0.0224089529 gap=0.149527311 queriedDot=-3.32958643E-06, actual raw 0.15614/0/0.149401218 at 0.001 s, returned movement stop=0.150000617/0 mountMove=0->0.001;mountTime=0.001;mountStepMetres=0;mountStepTravelled=0;nativePrepared=True;round=1;physicalDelta=0.001->0.001;approvedTick=True; committed:replacement:first-tick(origin=(0.15,0.15);cursor=1;waypoint#1=(0.15,0)(end);segment=0.15000014;delta=0.001;shift=0.00636821566;travel=0.15000014;snapped=True;stop=(0.15,0);stopX=0.150000617;stopY=0;stopZ=0;turnToTarget=44.9616852;turnCapacity=5.395397;baseTurnCapacity=0.72;direction=(0.7044446,-0.06653252);interior;admitted=True);speed=9;approvedTick=0.001;grantedMetres=0.009000001;effects=complete;allowedTick=0.001;allowedMetres=0.009000001;tick=0.001
```

**Corrected**

```text
PASS R34/R35 interior source almost final plane, deliveries 2:0.149999/0 -> 0.150000617/0, observed shift 0.00634000124/-0.0005987927, radial at full candidate 0.149527311, native plane dot -9.971749E-09, selected radial 0.15000014, stop (0.15,0.15) y=0, debit 0 rules 0 Standard 0, counter 0->0, physical step 0->0, query origins 0,0/0,0, movement observations source vertices 0.149999/0.1502/0.1506 source cursor=1 last=False snapped=False source final-plane dot=-2.21603682E-06 delivered cursor=1 last=True | tick=1 origin=(0.15,0.15) raw=(0.156,0.149) installedDot=-9.971749E-09 liveDot=0.0224089529 gap=0.149527311 queriedDot=-3.32958643E-06, actual raw , returned movement stop=0.1498/0.15 mountMove=first-tick-refused;tick=0.001;allowedTick=0.001;allowedMetres=0.009000001;frameAllowance=0.001;refused:no-affordable-strike-position(first-tick(origin=(0.15,0.15);cursor=1;waypoint#1=(0.15,0)(end);segment=0.15000014;delta=0.001;shift=0.00636821566;travel=0.15000014;snapped=True;stop=(0.15,0);stopX=0.150000617;stopY=0;stopZ=0;turnToTarget=44.9616852;turnCapacity=5.395397;baseTurnCapacity=0.72;direction=(0.7044446,-0.06653252);interior;admitted=False);interiorStopsTried=0;grant=27);allowedTick=0.001;allowedMetres=0.009000001;tick=0.001; refused:no-affordable-strike-position(first-tick(origin=(0.15,0.15);cursor=1;waypoint#1=(0.15,0)(end);segment=0.15000014;delta=0.001;shift=0.00636821566;travel=0.15000014;snapped=True;stop=(0.15,0);stopX=0.150000617;stopY=0;stopZ=0;turnToTarget=44.9616852;turnCapacity=5.395397;baseTurnCapacity=0.72;direction=(0.7044446,-0.06653252);interior;admitted=False);interiorStopsTried=0;grant=27);allowedTick=0.001;allowedMetres=0.009000001;tick=0.001
```

## later plane

**Baseline**

```text
PASS R34/R35 later plane, deliveries 2:0.1497/0 -> 0.1500006/0.0008, observed shift 0.0543816946/0.007162904, radial at full candidate 0.07293502, native plane dot -1.77798156E-05, selected radial 0.118398793, stop (0.037,0.038) y=0, debit 0.008333334 rules 0 Standard 0, counter 0->0, physical step 0->0, query origins 0,0/0,0, movement observations tick=1 origin=(0,0) raw=(0.037,0.038) installedDot=4.29770262E-06 liveDot=0.0168457963 gap=0.118398793 queriedDot=1.703535 | tick=2 origin=(0.037,0.038) raw=(0.092,0.045) installedDot=-1.77798156E-05 liveDot=0.008164559 gap=0.07293502 queriedDot=1.63554144, actual raw 0.0374989323/0/0.03770053 at 0.008333334 s, returned movement stop=0.0374989323/0.03770053 mountMove=0->0.008333334;mountTime=0.008333334;mountStepMetres=0;mountStepTravelled=0;nativePrepared=True;round=1;physicalDelta=0.008333334->0.008333334;approvedTick=True | stop=0.0374989323/0.03770053 mountMove=manufactured-terminal-refused;tick=0.008333334; committed:order:ordinary-movement(remaining-route(cursor=1;sourceCursor=1;routeMetres=0.150002733;end=(0.15,0);arrivalDisc=0.05;onPlannedSegment=False;liveLegMetres=0.150002733;liveLeg={perpendicular=0.000799988602347427;liveChordMetres=0.049997867106533429;liveChord=0.66668696406721384..1;liveSamples=51;plannedChord=0.071429002117753077..0.10714328897243379;atPlannedParameters=50};destinationMetres=0.1500006;liveHeading=True;admitted=True;arrivalNeedsExactStop=False);grant=27);approvedTick=0.008333334;grantedMetres=0.075;effects=complete;allowedTick=0.008333334;allowedMetres=0.075;tick=0.008333334
```

**Corrected**

```text
PASS R34/R35 later plane, deliveries 2:0.1497/0 -> 0.1500006/0.0008, observed shift 0.0543816946/0.007162904, radial at full candidate 0.07293502, native plane dot -1.77798156E-05, selected radial 0.118398793, stop (0.037,0.038) y=0, debit 0.008333334 rules 0 Standard 0, counter 0->0, physical step 0->0, query origins 0,0/0,0, movement observations tick=1 origin=(0,0) raw=(0.037,0.038) installedDot=4.29770262E-06 liveDot=0.0168457963 gap=0.118398793 queriedDot=1.703535 | tick=2 origin=(0.037,0.038) raw=(0.092,0.045) installedDot=-1.77798156E-05 liveDot=0.008164559 gap=0.07293502 queriedDot=1.63554144, actual raw 0.0374989323/0/0.03770053 at 0.008333334 s, returned movement stop=0.0374989323/0.03770053 mountMove=0->0.008333334;mountTime=0.008333334;mountStepMetres=0;mountStepTravelled=0;nativePrepared=True;round=1;physicalDelta=0.008333334->0.008333334;approvedTick=True | stop=0.0374989323/0.03770053 mountMove=manufactured-terminal-refused;tick=0.008333334; committed:order:ordinary-movement(remaining-route(cursor=1;sourceCursor=1;routeMetres=0.150002733;end=(0.15,0);arrivalDisc=0.05;onPlannedSegment=False;liveLegMetres=0.150002733;liveLeg={perpendicular=0.000799988602347427;liveChordMetres=0.049997867106533429;liveChord=0.66668696406721384..1;liveSamples=51;plannedChord=0.071429002117753077..0.10714328897243379;atPlannedParameters=50};destinationMetres=0.1500006;liveHeading=True;admitted=True;arrivalNeedsExactStop=False);grant=27);approvedTick=0.008333334;grantedMetres=0.075;effects=complete;allowedTick=0.008333334;allowedMetres=0.075;tick=0.008333334
```

## origin outward

**Baseline**

```text
FAIL R34/R35 origin outward, deliveries 2:0/0 -> 0.195/0, observed shift 0.1399519/0.03750003, radial at full candidate 0.07508334, native plane dot 0.0126843788, selected radial 0.205, stop (-0.01,0) y=0, debit 0 rules 0 Standard 0, counter 0->0, physical step 0->0, query origins 0,0/0,0, movement observations tick=1 origin=(-0.01,0) raw=(0.13,0.038) installedDot=0.0126843788 liveDot=0.01333486 gap=0.07508334 queriedDot=0.108019248, actual raw , returned movement stop=-0.01/0 mountMove=first-tick-refused;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;refused:no-affordable-strike-position(first-tick(origin=(-0.01,0);cursor=1;waypoint#1=(0.195,0)(end);segment=0.205;delta=0.0166666675;shift=0.144888878;travel=0.144888878;snapped=False;stop=(0.13,0.038);stopX=0.1299519;stopY=0;stopZ=0.03750003;turnToTarget=14.9999971;turnCapacity=21.9512177;baseTurnCapacity=12.000001;direction=(0.9330126,0.250000179);interior;admitted=False);interiorStopsTried=150;grant=27);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675; refused:no-affordable-strike-position(first-tick(origin=(-0.01,0);cursor=1;waypoint#1=(0.195,0)(end);segment=0.205;delta=0.0166666675;shift=0.144888878;travel=0.144888878;snapped=False;stop=(0.13,0.038);stopX=0.1299519;stopY=0;stopZ=0.03750003;turnToTarget=14.9999971;turnCapacity=21.9512177;baseTurnCapacity=12.000001;direction=(0.9330126,0.250000179);interior;admitted=False);interiorStopsTried=150;grant=27);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

**Corrected**

```text
PASS R34/R35 origin outward, deliveries 2:0/0 -> 0.195/0; 2:0/0 -> 0.148125/0, observed shift 0.1399519/0.03750003, radial at full candidate 0.0416715, native plane dot 0.00269189, selected radial 0, stop (0.148,0) y=0, debit 0.0166666675 rules 1 Standard 1, counter 0->0, physical step 0->0, query origins 0,0/0,0/-0.01,0, movement observations tick=1 origin=(-0.01,0) raw=(0.13,0.038) installedDot=0.0126843788 liveDot=0.01333486 gap=0.07508334 queriedDot=0.108019248 | tick=2 origin=(-0.01,0) raw=(0.13,0.038) installedDot=0.00269189 liveDot=0.00287362118 gap=0.0416715 queriedDot=0.108019248, actual raw 0.1299519/0/0.03750003 at 0.0166666675 s, returned movement stop=-0.01/0 mountMove=first-tick-deferred;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;deferred:awaiting-alternative-delivery(Delivered;requests=1);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675 | stop=0.148125/0 mountMove=0->0.0166666675;mountTime=0.0166666675;mountStepMetres=0;mountStepTravelled=0;nativePrepared=True;round=1;physicalDelta=0.0166666675->0.0166666675;approvedTick=True; committed:replacement:first-tick(origin=(-0.01,0);cursor=1;waypoint#1=(0.148,0)(end);segment=0.158125;delta=0.0166666675;shift=0.144888878;travel=0.158125;snapped=True;stop=(0.148,0);stopX=0.148125;stopY=0;stopZ=0;turnToTarget=14.9999971;turnCapacity=28.4584942;baseTurnCapacity=12.000001;direction=(0.9330126,0.250000179);interior;admitted=True);speed=9;approvedTick=0.0166666675;grantedMetres=0.15;effects=complete;allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

## opposed same source

**Baseline**

```text
FAIL R34/R35 opposed same source, deliveries 2:0/0 -> 0.195/0, observed shift 0/0, radial at full candidate 0.195, native plane dot 0.0380249955, selected radial 0.195, stop (0,0) y=0, debit 0 rules 0 Standard 0, counter 0->0, physical step 0->0, query origins 0,0/0,0, movement observations tick=1 origin=(0,0) raw=(0,0) installedDot=0.0380249955 liveDot=0.0380249955 gap=0.195 queriedDot=0.160000011, actual raw , returned movement stop=0/0 mountMove=first-tick-refused;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;refused:no-affordable-strike-position(first-tick(origin=(0,0);cursor=1;waypoint#1=(0.195,0)(end);segment=0.195;delta=0.0166666675;shift=0;travel=0;snapped=False;stop=(0,0);stopX=0;stopY=0;stopZ=0;turnToTarget=0;turnCapacity=12.000001;baseTurnCapacity=12.000001;direction=(0,0);interior;admitted=False);interiorStopsTried=150;grant=27);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675; refused:no-affordable-strike-position(first-tick(origin=(0,0);cursor=1;waypoint#1=(0.195,0)(end);segment=0.195;delta=0.0166666675;shift=0;travel=0;snapped=False;stop=(0,0);stopX=0;stopY=0;stopZ=0;turnToTarget=0;turnCapacity=12.000001;baseTurnCapacity=12.000001;direction=(0,0);interior;admitted=False);interiorStopsTried=150;grant=27);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

**Corrected**

```text
PASS R34/R35 opposed same source, deliveries 2:0/0 -> 0.195/0; 2:0/0 -> 0.148125/0, observed shift 0.15/0, radial at full candidate 0.00187501311, native plane dot -0.0002777363, selected radial 0, stop (0.148,0) y=0, debit 0.0164583325 rules 1 Standard 1, counter 0->0, physical step 0->0, query origins 0,0/0,0/0,0, movement observations tick=1 origin=(0,0) raw=(0,0) installedDot=0.0380249955 liveDot=0.0380249955 gap=0.195 queriedDot=0.160000011 | tick=2 origin=(0,0) raw=(0.15,0) installedDot=-0.0002777363 liveDot=-0.0002777363 gap=0.00187501311 queriedDot=0.1, actual raw 0.148125/0/0 at 0.0164583325 s, returned movement stop=0/0 mountMove=first-tick-deferred;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;deferred:awaiting-alternative-delivery(Delivered;requests=1);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675 | stop=0.148125/0 mountMove=0->0.0164583325;mountTime=0.0164583325;mountStepMetres=0;mountStepTravelled=0;nativePrepared=True;round=1;physicalDelta=0.0166666675->0.0164583325;approvedTick=True; committed:replacement:first-tick(origin=(0,0);cursor=1;waypoint#1=(0.148,0)(end);segment=0.148125;delta=0.0164583325;shift=0.148125;travel=0.148125;snapped=True;stop=(0.148,0);stopX=0.148125;stopY=0;stopZ=0;turnToTarget=0;turnCapacity=NaN;baseTurnCapacity=11.8499994;direction=(1,0);reaches-route-end;admitted=True);speed=9;approvedTick=0.0164583325;grantedMetres=0.148125;effects=complete;allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

## far lower closes

**Baseline**

```text
FAIL R34/R35 far lower closes, deliveries 2:0/0 -> 0.84/0, observed shift 0.0293628424/0.101920672, radial at full candidate 0.817019165, native plane dot 0.680935144, selected radial 0.84, stop (0,0) y=0, debit 0 rules 0 Standard 0, counter 0->0, physical step 0->0, query origins 0,0/0,0, movement observations tick=1 origin=(0,0) raw=(0.029,0.102) installedDot=0.680935144 liveDot=0.680935144 gap=0.817019165 queriedDot=0.680935144, actual raw , returned movement stop=0/0 mountMove=first-tick-refused;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;refused:route-arrival-not-admitted(remaining-route(cursor=1;sourceCursor=1;routeMetres=0.84;end=(0.84,0);arrivalDisc=0.003125;onPlannedSegment=False;liveLegMetres=0.84;liveLeg={perpendicular=0;liveChordMetres=0.003125000046566143;refusedOnLiveChordAt=0.99627976173317467;refusedPoint=(0.836874962,0);liveSamples=1};destinationMetres=0.84;liveHeading=True;admitted=False;arrivalNeedsExactStop=False));allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675; refused:route-arrival-not-admitted(remaining-route(cursor=1;sourceCursor=1;routeMetres=0.84;end=(0.84,0);arrivalDisc=0.003125;onPlannedSegment=False;liveLegMetres=0.84;liveLeg={perpendicular=0;liveChordMetres=0.003125000046566143;refusedOnLiveChordAt=0.99627976173317467;refusedPoint=(0.836874962,0);liveSamples=1};destinationMetres=0.84;liveHeading=True;admitted=False;arrivalNeedsExactStop=False));allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

**Corrected**

```text
PASS R34/R35 far lower closes, deliveries 2:0/0 -> 0.84/0; 2:0/0 -> 0.05093749/0, observed shift 0.0749999955/0.0749999955, radial at full candidate 0.0787655, native plane dot -0.00122568372, selected radial 0.05000879, stop (0.05,0.05) y=0, debit 0.0111111123 rules 1 Standard 1, counter 0->0, physical step 0->0, query origins 0,0/0,0/0,0, movement observations tick=1 origin=(0,0) raw=(0.029,0.102) installedDot=0.680935144 liveDot=0.680935144 gap=0.817019165 queriedDot=0.680935144 | tick=2 origin=(0,0) raw=(0.075,0.075) installedDot=-0.00122568372 liveDot=-0.00122568372 gap=0.0787655 queriedDot=0.64259994, actual raw 0.0500000045/0/0.05 at 0.0111111123 s, returned movement stop=0/0 mountMove=first-tick-deferred;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;deferred:awaiting-alternative-delivery(Delivered;requests=1);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675 | stop=0.0500000045/0.05 mountMove=0->0.0111111123;mountTime=0.0111111123;mountStepMetres=0;mountStepTravelled=0;nativePrepared=True;round=1;physicalDelta=0.0166666675->0.0111111123;approvedTick=True; committed:replacement:exact-terrain-stop:first-tick-interior(origin=(0,0);cursor=1;waypoint#1=(0.051,0)(end);delta=0.0111111123;fullDelta=0.0166666675;shift=0.07071068;travel=0.07071068;snapped=False;stop=(0.05,0.05);stopX=0.05;stopY=0;stopZ=0.05;direction=(0.49999997,0.49999997);passesWaypoint=True;interiorCandidate=100;admitted=True;fullAndWaypointRefused={first-tick(origin=(0,0);cursor=1;waypoint#1=(0.051,0)(end);segment=0.05093749;delta=0.008004055;shift=0.05093749;travel=0.05093749;snapped=True;stop=(0.051,0);stopX=0.05093749;stopY=4;stopZ=0;turnToTarge [excerpt ends]
```

## native denial rider first

**Baseline**

```text
PASS R34/R35 native denial rider first, old steering 0.752576649/-0.658504546 velocity^2=81, installed 2, zero cleared True, new first-tick velocity^2 0, new direct rule True, old live at replacement pass True, released True, prior intact at delivery True, first commit count 1 (generation 0->2), post-denial before actors close=False shouldApproachWhileStopped=True eligible=True nextApproachTicks=9223372036854775807 moveUnit=True wants=False result=None, actor order rider: oldFinished=True oldInMove=False result=Interrupt acted=False/horse: oldFinished=True oldInMove=False result=Interrupt acted=False, queries direct/error flank/error flank/error flank/complete flank/error flank/error flank/direct/error flank/error flank/error flank/complete flank/error flank/error flank/complete flank, displacement injected False, counter 0->0, physical 0->0, executed mountMove=first-tick-deferred;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;deferred:awaiting-alternative-delivery(Delivered;requests=1);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675 | mountMove=0->0.0133333327;mountTime=0.0133333327;mountStepMetres=0;mountStepTravelled=0;nativePrepared=True;round=1;physicalDelta=0.0166666675->0.0133333327;approvedTick=True, debit 0.0133333327, rules 1, Standard 1; committed:replacement:first-tick(origin=(0,0);cursor=1;waypoint#1=(0.12,0)(end);segment=0.12;delta=0.0133333327;shift=0.12;travel=0.12;snapped=True;stop=(0.12,0);stopX=0.12;stopY=4;stopZ=0;turnToTarget=0;turnCapacity=NaN;baseTurnCapacity=9.599999;direction=(1,0);reaches-route-end;admitted=True);speed=9;approvedTick=0.0133333327;grantedMetres=0.12;effects=complete;allowedT [excerpt ends]
```

**Corrected**

```text
PASS R34/R35 native denial rider first, old steering 0.752576649/-0.658504546 velocity^2=81, installed 2, zero cleared True, new first-tick velocity^2 0, new direct rule True, old live at replacement pass True, released True, prior intact at delivery True, first commit count 1 (generation 0->2), post-denial before actors close=False shouldApproachWhileStopped=True eligible=True nextApproachTicks=9223372036854775807 moveUnit=True wants=False result=None, actor order rider: oldFinished=True oldInMove=False result=Interrupt acted=False/horse: oldFinished=True oldInMove=False result=Interrupt acted=False, queries direct/error flank/error flank/error flank/complete flank/error flank/error flank/direct/error flank/error flank/error flank/complete flank/error flank/error flank/complete flank, displacement injected False, counter 0->0, physical 0->0, executed mountMove=first-tick-deferred;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;deferred:awaiting-alternative-delivery(Delivered;requests=1);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675 | mountMove=0->0.0133333327;mountTime=0.0133333327;mountStepMetres=0;mountStepTravelled=0;nativePrepared=True;round=1;physicalDelta=0.0166666675->0.0133333327;approvedTick=True, debit 0.0133333327, rules 1, Standard 1; committed:replacement:first-tick(origin=(0,0);cursor=1;waypoint#1=(0.12,0)(end);segment=0.12;delta=0.0133333327;shift=0.12;travel=0.12;snapped=True;stop=(0.12,0);stopX=0.12;stopY=4;stopZ=0;turnToTarget=0;turnCapacity=NaN;baseTurnCapacity=9.599999;direction=(1,0);reaches-route-end;admitted=True);speed=9;approvedTick=0.0133333327;grantedMetres=0.12;effects=complete;allowedT [excerpt ends]
```

## native denial horse first

**Baseline**

```text
PASS R34/R35 native denial horse first, old steering 0.752576649/-0.658504546 velocity^2=81, installed 2, zero cleared True, new first-tick velocity^2 0, new direct rule True, old live at replacement pass True, released True, prior intact at delivery True, first commit count 1 (generation 0->2), post-denial before actors close=False shouldApproachWhileStopped=True eligible=True nextApproachTicks=9223372036854775807 moveUnit=True wants=False result=None, actor order horse: oldFinished=True oldInMove=False result=Success acted=True/rider: oldFinished=True oldInMove=False result=Success acted=True, queries direct/error flank/error flank/error flank/complete flank/error flank/error flank/direct/error flank/error flank/error flank/complete flank/error flank/error flank/complete flank, displacement injected False, counter 0->0, physical 0->0, executed mountMove=first-tick-deferred;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;deferred:awaiting-alternative-delivery(Delivered;requests=1);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675 | mountMove=0->0.0133333327;mountTime=0.0133333327;mountStepMetres=0;mountStepTravelled=0;nativePrepared=True;round=1;physicalDelta=0.0166666675->0.0133333327;approvedTick=True, debit 0.0133333327, rules 1, Standard 1; committed:replacement:first-tick(origin=(0,0);cursor=1;waypoint#1=(0.12,0)(end);segment=0.12;delta=0.0133333327;shift=0.12;travel=0.12;snapped=True;stop=(0.12,0);stopX=0.12;stopY=4;stopZ=0;turnToTarget=0;turnCapacity=NaN;baseTurnCapacity=9.599999;direction=(1,0);reaches-route-end;admitted=True);speed=9;approvedTick=0.0133333327;grantedMetres=0.12;effects=complete;allowedTick=0. [excerpt ends]
```

**Corrected**

```text
PASS R34/R35 native denial horse first, old steering 0.752576649/-0.658504546 velocity^2=81, installed 2, zero cleared True, new first-tick velocity^2 0, new direct rule True, old live at replacement pass True, released True, prior intact at delivery True, first commit count 1 (generation 0->2), post-denial before actors close=False shouldApproachWhileStopped=True eligible=True nextApproachTicks=9223372036854775807 moveUnit=True wants=False result=None, actor order horse: oldFinished=True oldInMove=False result=Success acted=True/rider: oldFinished=True oldInMove=False result=Success acted=True, queries direct/error flank/error flank/error flank/complete flank/error flank/error flank/direct/error flank/error flank/error flank/complete flank/error flank/error flank/complete flank, displacement injected False, counter 0->0, physical 0->0, executed mountMove=first-tick-deferred;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;deferred:awaiting-alternative-delivery(Delivered;requests=1);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675 | mountMove=0->0.0133333327;mountTime=0.0133333327;mountStepMetres=0;mountStepTravelled=0;nativePrepared=True;round=1;physicalDelta=0.0166666675->0.0133333327;approvedTick=True, debit 0.0133333327, rules 1, Standard 1; committed:replacement:first-tick(origin=(0,0);cursor=1;waypoint#1=(0.12,0)(end);segment=0.12;delta=0.0133333327;shift=0.12;travel=0.12;snapped=True;stop=(0.12,0);stopX=0.12;stopY=4;stopZ=0;turnToTarget=0;turnCapacity=NaN;baseTurnCapacity=9.599999;direction=(1,0);reaches-route-end;admitted=True);speed=9;approvedTick=0.0133333327;grantedMetres=0.12;effects=complete;allowedTick=0. [excerpt ends]
```

## displaced to partial

**Baseline**

```text
PASS R34/R35 displaced to partial, old steering 0.752576649/-0.658504546 velocity^2=81, installed 1, zero cleared True, new first-tick velocity^2 NaN, new direct rule False, old live at replacement pass True, released False, prior intact at delivery False, first commit count 0 (generation 0->-1), post-denial before actors close=False shouldApproachWhileStopped=True eligible=True nextApproachTicks=9223372036854775807 moveUnit=True wants=False result=None, actor order rider: oldFinished=True oldInMove=False result=Interrupt acted=False/horse: oldFinished=True oldInMove=False result=Interrupt acted=False, queries direct/error flank/error flank/error flank/complete flank/error flank/error flank/direct/error flank/error flank/error flank/complete flank/error flank/error flank/Partial, displacement injected True, counter 0->0, physical 0->0, executed mountMove=first-tick-deferred;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;deferred:awaiting-alternative-delivery(Delivered;requests=1);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675, debit 0, rules 0, Standard 0; refused:order-ended-before-first-tick
```

**Corrected**

```text
PASS R34/R35 displaced to partial, old steering 0.752576649/-0.658504546 velocity^2=81, installed 1, zero cleared True, new first-tick velocity^2 NaN, new direct rule False, old live at replacement pass True, released False, prior intact at delivery False, first commit count 0 (generation 0->-1), post-denial before actors close=False shouldApproachWhileStopped=True eligible=True nextApproachTicks=9223372036854775807 moveUnit=True wants=False result=None, actor order rider: oldFinished=True oldInMove=False result=Interrupt acted=False/horse: oldFinished=True oldInMove=False result=Interrupt acted=False, queries direct/error flank/error flank/error flank/complete flank/error flank/error flank/direct/error flank/error flank/error flank/complete flank/error flank/error flank/Partial, displacement injected True, counter 0->0, physical 0->0, executed mountMove=first-tick-deferred;tick=0.0166666675;allowedTick=0.0166666675;allowedMetres=0.15;frameAllowance=0.0166666675;deferred:awaiting-alternative-delivery(Delivered;requests=1);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675, debit 0, rules 0, Standard 0; refused:order-ended-before-first-tick
```

## shifted corner redelivery

**Baseline**

```text
FAIL R35 shifted corner redelivery, queries direct/closed flank/closed flank/closed flank/complete flank at X=0.12/closed flank/closed flank/direct/closed flank/closed flank/closed flank/complete flank at X=0.12/closed flank/closed flank/complete flank at X=0.129, delivered 0/0/0 -> 0/0/0.3250006 cursor=1 cache=0/0.3250006 | 0/0/0 -> 0.12/0/0 cursor=1 cache=0.12/0, click generation 0->0, click target hostile-prior, hold at click True, hold at first delivery True, click ownership intact at delivery True, actual final 0/0/0, debit 0, rules 0, Standard 0; alternative-revalidated=True;mountGrant=single-move-first-tick;routeMetres=0.12;selectedCentre=0.12/0/0.007975467;reissuedCentre=0.12/0/0; refused:no-affordable-strike-position(first-tick(origin=(0,0);cursor=1;waypoint#1=(0.12,0)(end);segment=0.12;delta=0.0133333327;shift=0.12;travel=0.12;snapped=True;stop=(0.12,0);stopX=0.12;stopY=0;stopZ=0;turnToTarget=0;turnCapacity=NaN;baseTurnCapacity=9.599999;direction=(1,0);reaches-route-end;admitted=False);interiorStopsTried=150;grant=27);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

**Corrected**

```text
PASS R35 shifted corner redelivery, queries direct/closed flank/closed flank/closed flank/complete flank at X=0.12/closed flank/closed flank/direct/closed flank/closed flank/closed flank/complete flank at X=0.12/closed flank/closed flank/complete flank at X=0.129, delivered 0/0/0 -> 0/0/0.3250006 cursor=1 cache=0/0.3250006 | 0/0/0 -> 0.129/0/0 -> 0.129/0/0.007975474 cursor=1 cache=0.129/0, click generation 0->0, click target hostile-prior, hold at click True, hold at first delivery True, click ownership intact at delivery True, actual final 0.100000009/0/0, debit 0.0111111123, rules 1, Standard 1; alternative-revalidated=True;mountGrant=single-move-first-tick;routeMetres=0.136975467;selectedSegment=2;selectedArc=0.127975464;selectedCentre=0.12/0/0.007975467;reissuedSegment=2;reissuedArc=0.136975467;reissuedCentre=0.129/0/0.007975474; committed:replacement:first-tick-interior(origin=(0,0);cursor=1;waypoint#1=(0.129,0)(interior);delta=0.0111111123;fullDelta=0.0166666675;shift=0.100000009;travel=0.100000009;snapped=False;stop=(0.1,0);stopX=0.100000009;stopY=0;stopZ=0;direction=(1,0);passesWaypoint=False;interiorCandidate=100;admitted=True;fullAndWaypointRefused={first-tick(origin=(0,0);cursor=1;waypoint#1=(0.129,0)(interior);segment=0.129;delta=0.0143333329;shift=0.129;travel=0.129;snapped=False;stop=(0.129,0);stopX=0.129;stopY=0;stopZ=0;turnToTarget=0;turnCapacity=NaN;baseTurnCapacity=10.32;direction=(1,0);stops-at-waypoint;admitted=False)});speed=9;approvedTick=0.0111111123;grantedMetres=0.100000009;effects=complete;allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

## fresh corner redelivery

**Baseline**

```text
FAIL R35 fresh corner redelivery, queries direct/closed flank/closed flank/closed flank/complete flank at X=0.12/closed flank/closed flank/direct/closed flank/closed flank/closed flank/complete flank at X=0.12/closed flank/closed flank/complete flank at X=0.135, delivered 0/0/0 -> 0/0/0.3250006 cursor=1 cache=0/0.3250006 | 0/0/0 -> 0.12/0/0 cursor=1 cache=0.12/0, click generation 0->0, click target hostile-prior, hold at click True, hold at first delivery True, click ownership intact at delivery True, actual final 0/0/0, debit 0, rules 0, Standard 0; alternative-revalidated=True;mountGrant=single-move-first-tick;routeMetres=0.12;selectedCentre=0.12/0/0.007975467;reissuedCentre=0.12/0/0; refused:no-affordable-strike-position(first-tick(origin=(0,0);cursor=1;waypoint#1=(0.12,0)(end);segment=0.12;delta=0.0133333327;shift=0.12;travel=0.12;snapped=True;stop=(0.12,0);stopX=0.12;stopY=0;stopZ=0;turnToTarget=0;turnCapacity=NaN;baseTurnCapacity=9.599999;direction=(1,0);reaches-route-end;admitted=False);interiorStopsTried=150;grant=27);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

**Corrected**

```text
PASS R35 fresh corner redelivery, queries direct/closed flank/closed flank/closed flank/complete flank at X=0.12/closed flank/closed flank/direct/closed flank/closed flank/closed flank/complete flank at X=0.12/closed flank/closed flank/complete flank at X=0.135, delivered 0/0/0 -> 0/0/0.3250006 cursor=1 cache=0/0.3250006 | 0/0/0 -> 0.135/0/0 -> 0.135/0/0.007975146 cursor=1 cache=0.135/0, click generation 0->0, click target hostile-prior, hold at click True, hold at first delivery True, click ownership intact at delivery True, actual final 0.100000009/0/0, debit 0.0111111123, rules 1, Standard 1; alternative-revalidated=True;mountGrant=single-move-first-tick;routeMetres=0.142975152;selectedSegment=2;selectedArc=0.127975464;selectedCentre=0.12/0/0.007975467;reissuedSegment=2;reissuedArc=0.142975152;reissuedCentre=0.135/0/0.007975146; committed:replacement:first-tick-interior(origin=(0,0);cursor=1;waypoint#1=(0.135,0)(interior);delta=0.0111111123;fullDelta=0.0166666675;shift=0.100000009;travel=0.100000009;snapped=False;stop=(0.1,0);stopX=0.100000009;stopY=0;stopZ=0;direction=(1,0);passesWaypoint=False;interiorCandidate=100;admitted=True;fullAndWaypointRefused={first-tick(origin=(0,0);cursor=1;waypoint#1=(0.135,0)(interior);segment=0.135;delta=0.0150000006;shift=0.135;travel=0.135;snapped=False;stop=(0.135,0);stopX=0.135;stopY=0;stopZ=0;turnToTarget=0;turnCapacity=NaN;baseTurnCapacity=10.8;direction=(1,0);stops-at-waypoint;admitted=False)});speed=9;approvedTick=0.0111111123;grantedMetres=0.100000009;effects=complete;allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

## same-route ordinary

**Baseline**

```text
PASS R35 same-route ordinary, queries direct/direct, delivered 0/4/0 -> 0.3500006/4/0 cursor=1 cache=0.3500006/0, click generation 0->2, click target hostile-1, hold at click True, hold at first delivery False, click ownership intact at delivery True, actual final 0.3500006/4/0, debit 0.0500000045, rules 1, Standard 1; proven=True;routeMetres=0.3500006;grant=27;mountGrant=granted;firstTick=False;probe=route(opening=0.300000578..0.4(route end);openings=2;destination=0.3500006;radius=0.05);click{executor=rider,mode=ordinary,weapon=d3a919,reach=1.5};revalidation{executor=rider,mode=ordinary,weapon=d3a919,reach=1.5};dispatch{executor=rider,mode=ordinary,weapon=d3a919,reach=1.5}; committed:order:ordinary-movement(remaining-route(cursor=1;sourceCursor=1;routeMetres=0.3500006;end=(0.35,0);arrivalDisc=0.05;onPlannedSegment=False;liveLegMetres=0.3500006;liveLeg={perpendicular=0;liveChordMetres=0.050000000745058039;liveChord=0.85714309586513915..1;liveSamples=51;plannedChord=0.75000146217642039..0.87500146217642039;atPlannedParameters=51};destinationMetres=0.3500006;liveHeading=True;admitted=True;arrivalNeedsExactStop=False);grant=27);approvedTick=0.0166666675;grantedMetres=0.15;effects=complete;allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

**Corrected**

```text
PASS R35 same-route ordinary, queries direct/direct, delivered 0/4/0 -> 0.3500006/4/0 cursor=1 cache=0.3500006/0, click generation 0->2, click target hostile-1, hold at click True, hold at first delivery False, click ownership intact at delivery True, actual final 0.3500006/4/0, debit 0.0500000045, rules 1, Standard 1; proven=True;routeMetres=0.3500006;grant=27;mountGrant=granted;firstTick=False;probe=route(opening=0.300000578..0.4(route end);openings=2;destination=0.3500006;radius=0.05);click{executor=rider,mode=ordinary,weapon=1f1f71a,reach=1.5};revalidation{executor=rider,mode=ordinary,weapon=1f1f71a,reach=1.5};dispatch{executor=rider,mode=ordinary,weapon=1f1f71a,reach=1.5}; committed:order:ordinary-movement(remaining-route(cursor=1;sourceCursor=1;routeMetres=0.3500006;end=(0.35,0);arrivalDisc=0.05;onPlannedSegment=False;liveLegMetres=0.3500006;liveLeg={perpendicular=0;liveChordMetres=0.050000000745058039;liveChord=0.85714309586513915..1;liveSamples=51;plannedChord=0.75000146217642039..0.87500146217642039;atPlannedParameters=51};destinationMetres=0.3500006;liveHeading=True;admitted=True;arrivalNeedsExactStop=False);grant=27);approvedTick=0.0166666675;grantedMetres=0.15;effects=complete;allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

## same-route becomes restricted

**Baseline**

```text
FAIL R35 same-route becomes restricted, queries direct/direct, delivered 0/4/0 -> 0.3500006/4/0 cursor=1 cache=0.3500006/0, click generation 0->2, click target hostile-1, hold at click True, hold at first delivery False, click ownership intact at delivery True, actual final 0/0/0, debit 0, rules 0, Standard 0; proven=True;routeMetres=0.3500006;grant=27;mountGrant=granted;firstTick=False;probe=route(opening=0.300000578..0.4(route end);openings=2;destination=0.3500006;radius=0.05);click{executor=rider,mode=ordinary,weapon=1f1f71a,reach=1.5};revalidation{executor=rider,mode=ordinary,weapon=1f1f71a,reach=1.5};dispatch{executor=rider,mode=ordinary,weapon=1f1f71a,reach=1.5}; refused:no-affordable-strike-position(first-tick(origin=(0,0);cursor=1;waypoint#1=(0.35,0)(end);segment=0.3500006;delta=0.0166666675;shift=0.15;travel=0.15;snapped=False;stop=(0.15,0);stopX=0.15;stopY=0;stopZ=0;turnToTarget=0;turnCapacity=12.000001;baseTurnCapacity=12.000001;direction=(1,0);interior;admitted=False);interiorStopsTried=150;grant=27);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

**Corrected**

```text
PASS R35 same-route becomes restricted, queries direct/direct/direct, delivered 0/4/0 -> 0.3500006/4/0 cursor=1 cache=0.3500006/0 | 0/4/0 -> 0.12/4/0 cursor=1 cache=0.12/0, click generation 0->2, click target hostile-1, hold at click True, hold at first delivery False, click ownership intact at delivery True, actual final 0.12/4/0, debit 0.0133333327, rules 1, Standard 1; alternative-revalidated=True;mountGrant=single-move-first-tick;routeMetres=0.12;selectedSegment=1;selectedArc=0.12;selectedCentre=0.12/4/0;reissuedSegment=1;reissuedArc=0.12;reissuedCentre=0.12/4/0; committed:order:first-tick(origin=(0,0);cursor=1;waypoint#1=(0.12,0)(end);segment=0.12;delta=0.0133333327;shift=0.12;travel=0.12;snapped=True;stop=(0.12,0);stopX=0.12;stopY=4;stopZ=0;turnToTarget=0;turnCapacity=NaN;baseTurnCapacity=9.599999;direction=(1,0);reaches-route-end;admitted=True);speed=9;approvedTick=0.0133333327;grantedMetres=0.12;effects=complete;allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

## upper choices farther turning eye sees

**Baseline**

```text
FAIL R36 upper choices farther turning eye sees, planning 8, deliveries 0.08 waypoint=1 cache=0.08, actual eye 0/1.6/0.04, steered samples 0.06964722/5.6/0.03863703 admitted=False | 0.06813834/5.6/0.0382007957 admitted=False | 0.06838861/5.6/0.03827761 admitted=False | 0.06863938/5.6/0.0383527875 admitted=False | 0.0688906461/5.6/0.03842632 admitted=False | 0.06914238/5.6/0.0384982079 admitted=False | 0.06939458/5.6/0.03856845 admitted=False, debit 0, rules 0, Standard 0; refused:no-affordable-strike-position(first-tick(origin=(0,0);cursor=1;waypoint#1=(0.08,0)(end);segment=0.08;delta=0.009202455;shift=0.08;travel=0.08;snapped=True;stop=(0.08,0);stopX=0.08;stopY=4;stopZ=0;turnToTarget=14.9999971;turnCapacity=31.058279;baseTurnCapacity=6.62576771;direction=(0.9330126,0.250000179);reaches-route-end;admitted=False);interiorStopsTried=150;grant=27);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

**Corrected**

```text
PASS R36 upper choices farther turning eye sees, planning 8/12, deliveries 0.08 waypoint=1 cache=0.08 | 0.12 waypoint=1 cache=0.12, actual eye 0.109647229/5.6/0.03863703, steered samples 0.06964722/5.6/0.03863703 admitted=False | 0.06813834/5.6/0.0382007957 admitted=False | 0.06838861/5.6/0.03827761 admitted=False | 0.06863938/5.6/0.0383527875 admitted=False | 0.0688906461/5.6/0.03842632 admitted=False | 0.06914238/5.6/0.0384982079 admitted=False | 0.06939458/5.6/0.03856845 admitted=False | 0.109647229/5.6/0.03863703 admitted=True, debit 0.0138036823, rules 1, Standard 1; committed:replacement:first-tick(origin=(0,0);cursor=1;waypoint#1=(0.12,0)(end);segment=0.12;delta=0.0138036823;shift=0.12;travel=0.12;snapped=True;stop=(0.12,0);stopX=0.12;stopY=4;stopZ=0;turnToTarget=14.9999971;turnCapacity=31.05828;baseTurnCapacity=9.938651;direction=(0.9330126,0.250000179);reaches-route-end;admitted=True);speed=9;approvedTick=0.0138036823;grantedMetres=0.124233142;effects=complete;allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

## upper choices both actual eyes blind

**Baseline**

```text
FAIL R36 upper choices both actual eyes blind, planning 8, deliveries 0.08 waypoint=1 cache=0.08, actual eye 0/1.6/0.04, steered samples 0.06964722/5.6/0.03863703 admitted=False | 0.06813834/5.6/0.0382007957 admitted=False | 0.06838861/5.6/0.03827761 admitted=False | 0.06863938/5.6/0.0383527875 admitted=False | 0.0688906461/5.6/0.03842632 admitted=False | 0.06914238/5.6/0.0384982079 admitted=False | 0.06939458/5.6/0.03856845 admitted=False, debit 0, rules 0, Standard 0; refused:no-affordable-strike-position(first-tick(origin=(0,0);cursor=1;waypoint#1=(0.08,0)(end);segment=0.08;delta=0.009202455;shift=0.08;travel=0.08;snapped=True;stop=(0.08,0);stopX=0.08;stopY=4;stopZ=0;turnToTarget=14.9999971;turnCapacity=31.058279;baseTurnCapacity=6.62576771;direction=(0.9330126,0.250000179);reaches-route-end;admitted=False);interiorStopsTried=150;grant=27);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

**Corrected**

```text
PASS R36 upper choices both actual eyes blind, planning 8/12, deliveries 0.08 waypoint=1 cache=0.08 | 0.12 waypoint=1 cache=0.12, actual eye 0/1.6/0.04, steered samples 0.06964722/5.6/0.03863703 admitted=False | 0.06813834/5.6/0.0382007957 admitted=False | 0.06838861/5.6/0.03827761 admitted=False | 0.06863938/5.6/0.0383527875 admitted=False | 0.0688906461/5.6/0.03842632 admitted=False | 0.06914238/5.6/0.0384982079 admitted=False | 0.06939458/5.6/0.03856845 admitted=False | 0.109647229/5.6/0.03863703 admitted=False, debit 0, rules 0, Standard 0; refused:no-affordable-strike-position(first-tick(origin=(0,0);cursor=1;waypoint#1=(0.12,0)(end);segment=0.12;delta=0.0138036823;shift=0.12;travel=0.12;snapped=True;stop=(0.12,0);stopX=0.12;stopY=4;stopZ=0;turnToTarget=14.9999971;turnCapacity=31.05828;baseTurnCapacity=9.938651;direction=(0.9330126,0.250000179);reaches-route-end;admitted=False);interiorStopsTried=150;grant=27);allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

## height-independent arrival cover

**Baseline**

```text
PASS R31-F3 height-independent arrival cover, proof provisional-terrain-stop(destination=0.18;snapCentre=False;liveCentre=False);lateralQueries=6, sample True, physical stop (0,0), debit 0, strikes 0; refused:route-arrival-not-admitted(remaining-route(cursor=1;sourceCursor=1;routeMetres=0.18;end=(0.18,0);arrivalDisc=0.003125;onPlannedSegment=False;liveLegMetres=0.18;liveLeg={perpendicular=0;liveChordMetres=0.0031250000465661309;refusedOnLiveChordAt=0.9881944449187291;refusedPoint=(0.177875012,0);liveSamples=2};destinationMetres=0.18;liveHeading=True;admitted=False;arrivalNeedsExactStop=False));allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```

**Corrected**

```text
PASS R31-F3 height-independent arrival cover, proof provisional-terrain-stop(destination=0.18;snapCentre=False;liveCentre=False);lateralQueries=6, sample True, physical stop (0,0), debit 0, strikes 0; refused:route-arrival-not-admitted(remaining-route(cursor=1;sourceCursor=1;routeMetres=0.18;end=(0.18,0);arrivalDisc=0.003125;onPlannedSegment=False;liveLegMetres=0.18;liveLeg={perpendicular=0;liveChordMetres=0.0031250000465661309;refusedOnLiveChordAt=0.9881944449187291;refusedPoint=(0.177875012,0);liveSamples=2};destinationMetres=0.18;liveHeading=True;admitted=False;arrivalNeedsExactStop=False));allowedTick=0.0166666675;allowedMetres=0.15;tick=0.0166666675
```
