"""View groups and shared surface filters for the relief maps and shadow volumes."""
from pathlib import Path
import numpy as np


ROOT = Path(__file__).resolve().parents[1] / 'Assets/Content/Resources'
MILA_SHEETS = frozenset(
    'Mila MilaTurn MilaLow MilaStride MilaPass MilaGuard AimAngles AimLine ReloadAngles '
    'ReloadLine BraceAngles BraceLine MilaLift MilaRally MilaKneel MilaBrace EscortFront '
    'EscortNear EscortSide EscortFar EscortBack MilaOffer MilaBurden MilaInspect MilaTaste '
    'MilaFilter MilaFloor MilaShelf EscortReturn MilaTalk Talk Armed Step Stride '
    'DashInk Cover Partner Reflex Remedies FirstAid Passage RailQuiet RailWords RailFire RailLean SprintForward '
    'RunArc SprintBack RushAxis RushReturn RushSwing CrossRun RushReach ProwlCross ProwlNear '
    'PassWater PassRawWater PassStew PassMilk PassBandage PassDressing PassTablets PassTape PassLamp '
    'PassCloth PassScrap PassFilter PassRattle PassPistolRounds PassRifleRounds PassShells PassBroth '
    'PassSweetDrink PassMedkit PassBedroll PassBundle PassPistol PassPipe PassPump PassCarbine '
    'PassKnife PassHatchet PassHot PassFull MealWater MealMilk MealStew MealBroth MealSweet PassFood '
    'PassTools PassMedical PassAmmo '
    'ProwlFar ProwlReturn ProwlAxis FootPlant'.split())
STILL = 'Idle Turn30 Turn60 Side Turn120 Turn150 Back'.split()
ROWS_OF_ART = [
    STILL,
    'LowFront LowNear LowSide LowFar LowBack'.split(),
    'Ready PistolNear PistolSide PistolFar PistolBack'.split(),
    'WatchRifle RifleNear RifleSide RifleFar RifleBack'.split(),
    'AimFront Aim AimSide AimFar AimBack'.split(),
    'AimRifleFront AimRifle AimRifleSide AimRifleFar AimRifleBack'.split(),
    'ReloadFront Reload ReloadSide ReloadFar ReloadBack'.split(),
    'ReloadRifleFront ReloadRifle ReloadRifleSide ReloadRifleFar ReloadRifleBack'.split(),
    'BraceFront BraceNear BraceSide BraceFar BraceBack'.split(),
    'BraceRifleFront BraceRifleNear BraceRifleSide BraceRifleFar BraceRifleBack'.split(),
    *[[f'Land{view}{i}' for view in ('Front', 'Near', 'Side', 'Far', 'Back')] for i in (1, 2)],
    *[[f'{type_}{view}{i}' for view in ('Front', 'Near', 'Side', 'Far', 'Back')]
      for type_ in ('Scout', 'Patrol') for i in range(1, 5)],
    *[[pose + str(step) for pose in series] for series in (
        ('Front', 'Near', 'Walk', 'Far', 'Away'),
        ('RunFront', 'RunNear', 'Sprint', 'RunFar', 'RunBack'),
        ('ProwlFront', 'ProwlNear', 'Sneak', 'ProwlFar', 'ProwlBack')
    ) for step in range(1, 5)]
]

# Matching heights of the front and profile silhouettes, measured from the soles.
STANDING_LEVELS = [
    [0, 66, 113, 163, 206, 249, 281, 355, 388, 445, 500, 552, 599, 693, 776, 844, 881, 964, 1000],
    [0, 60, 111, 168, 206, 249, 281, 356, 388, 444, 495, 554, 600, 694, 780, 846, 892, 966, 1000],
]


def smooth(a, axis, passes=1):
    for _ in range(passes):
        front = np.take(a, np.maximum(0, np.arange(a.shape[axis])-1), axis=axis)
        back = np.take(a, np.minimum(a.shape[axis]-1, np.arange(a.shape[axis])+1), axis=axis)
        a = (front + 2 * a + back) * .25
    return a


def limit_span(values, axis, rate):
    """Bound stretch in both directions. Keeps wrists and boot soles intact."""
    if axis == 1:
        return limit_span(values.T, 0, rate).T
    span = np.arange(len(values))[:, None] * rate
    lower = np.minimum(np.minimum.accumulate(values - span, 0) + span,
                       np.minimum.accumulate((values + span)[::-1], 0)[::-1] - span)
    upper = np.maximum(np.maximum.accumulate(values + span, 0) - span,
                       np.maximum.accumulate((values - span)[::-1], 0)[::-1] + span)
    return (lower + upper) * .5
