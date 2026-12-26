// A stepped help or explanation panel: renders the representation with the delivered step state and offers
// "Next step". The step text is a code resolved by the dictionaries; it is announced, and so is that a step reveals.
import { Button, Paragraph } from "@digdir/designsystemet-react";
import type { InstanceDto, StepDto, StepKind } from "../api/types";
import { translate, translateCode, type Lang } from "../i18n";
import { Groups, type GroupsState } from "./math/Counters";
import { MakeTen, type MakeTenState } from "./math/MakeTen";
import { TenFrame, type Cell } from "./math/TenFrame";
import { FractionText } from "./math/Fraction";
import { CommonPartsStep, FractionStep, type CommonPartsState, type FractionState } from "./math/FractionFigures";
import { ShareStep, isShareFigure, type ShareState } from "./math/PercentFigures";
import { ShapeStep, isShapeFigure, measureOf, type ShapeState } from "./math/ShapeFigures";
import { PowerStep, isPowerFigure, type PowerState } from "./math/PowerFigures";
import { MultiplicationStep, isMultiplicationFigure, type MultiplicationState } from "./math/MultiplicationFigures";
import { SignedStep, isSignedFigure, type SignedState } from "./math/SignedFigures";
import { InverseStepsStep, type InverseStepsState } from "./math/EquationSteps";
import { OrderStepsStep, isOrderForm, type OrderStepsState } from "./math/OrderSteps";
import { CommonListsStep, isCommonForm, type CommonListsState } from "./math/CommonLists";
import { PlaceTableStep, type PlaceTableState } from "./math/PlaceTable";
import { UnitLadderStep, type UnitLadderState } from "./math/UnitLadder";
import { AngleStep, type AngleState } from "./math/AngleFigure";
import { MeanStep, type MeanState } from "./math/MeanBars";
import { CuboidStep, SurfaceStep, type CuboidState, type SurfaceState } from "./math/CuboidFigure";
import { TriangleAreaStep, type TriangleAreaState } from "./math/TriangleAreaFigure";
import { ParallelogramAreaStep, type ParallelogramAreaState } from "./math/ParallelogramAreaFigure";
import { CircleAreaStep, type CircleAreaState } from "./math/CircleAreaFigure";
import { CircleMeasureStep, type CircleMeasureState } from "./math/CircleMeasureFigure";
import { CylinderStep, type CylinderState } from "./math/CylinderFigure";
import { TravelStep, type TravelState } from "./math/TravelRoad";
import { TravelSpeedStep, type TravelSpeedState } from "./math/TravelRoad";
import { MapScaleStep, type MapScaleState } from "./math/MapScaleFigure";
import { InterestStep, type InterestState } from "./math/InterestBar";
import { ChoiceStep, type ChoiceState } from "./math/ChoiceGrid";
import { PowerRuleStep, type PowerRuleState } from "./math/FactorRows";
import { StandardFormStep, type StandardFormState } from "./math/TensLadder";
import { LikeTermsStep, type LikeTermsState } from "./math/XTiles";
import { BracketBoxStep, type BracketBoxState } from "./math/BracketBox";
import { FactorBoxStep, type FactorBoxState } from "./math/FactorBox";
import { GrowthStep, type GrowthState } from "./math/GrowthBar";
import { GrowthYearsStep, type GrowthYearsState } from "./math/GrowthYears";
import { EquationPairStep, type EquationPairState } from "./math/EquationPair";
import { TakeAwayStep, type TakeAwayState } from "./math/TakeAway";
import { TwoDigitSumStep, type TwoDigitSumState } from "./math/TwoDigitSum";
import { TwoDigitDifferenceStep, type TwoDigitDifferenceState } from "./math/TwoDigitDifference";
import { TwoDigitProductStep, type TwoDigitProductState } from "./math/TwoDigitProduct";
import { RemainderStep, type RemainderState } from "./math/RemainderBar";
import { TwoDigitQuotientStep, type TwoDigitQuotientState } from "./math/TwoDigitQuotient";
import { SimilarStep, type SimilarState } from "./math/SimilarTriangles";
import { LongProductStep, type LongProductState } from "./math/LongProduct";
import { ExpectedStep, type ExpectedState } from "./math/ExpectedCount";
import { PolygonStep, type PolygonState } from "./math/PolygonFan";
import { SpeedStep, type SpeedState } from "./math/SpeedTable";
import { LineZeroStep, type LineZeroState } from "./math/LineZero";
import { AreaUnitStep, type AreaUnitState } from "./math/AreaUnitGrid";
import { PyramidStep, type PyramidState } from "./math/PyramidFigure";
import { CircleStep, type CircleState } from "./math/CircleFigure";
import { TrapezoidAreaStep, type TrapezoidAreaState } from "./math/TrapezoidAreaFigure";
import { SubstitutionStep, type SubstitutionState } from "./math/SubstitutionFigure";
import { RateStep, type RateState } from "./math/RateTable";
import { RatioStep, type RatioState } from "./math/RatioBar";
import { DiscountStep, type DiscountState } from "./math/DiscountBar";
import { MarkupStep, type MarkupState } from "./math/MarkupBar";
import { DistanceStep, type DistanceState } from "./math/DistanceBar";
import { SlopeStep, type SlopeState } from "./math/SlopeGrid";
import { InterceptStep, type InterceptState } from "./math/InterceptGrid";
import { DataRangeStep, type DataRangeState } from "./math/RangeLine";
import { NumberSequenceStep, type NumberSequenceState } from "./math/SequenceSteps";
import { MedianStep, type MedianState } from "./math/MedianLine";
import { FindPercentStep, type FindPercentState } from "./math/FindPercentBar";
import { ProbabilityStep, type ProbabilityState } from "./math/ProbabilityBalls";
import { ProductGridStep, type ProductGridState } from "./math/ProductGrid";
import { SharedGridStep, type SharedGridState } from "./math/SharedGrid";
import { QuotientBarsStep, type QuotientBarsState } from "./math/QuotientBars";
import { DecimalAreaStep, type DecimalAreaState } from "./math/DecimalArea";
import { PlaceShiftStep, type PlaceShiftState } from "./math/PlaceShift";
import { DecimalBarStep, type DecimalBarState } from "./math/DecimalBar";
import { FitBarStep, type FitBarState } from "./math/FitBar";
import { DecimalSquareStep, type DecimalSquareState } from "./math/DecimalSquare";
import { PlaceSquareStep, type PlaceSquareState } from "./math/PlaceSquare";
import { JoinedBarStep, type JoinedBarState } from "./math/JoinedBar";
import { MixedBarsStep, RepeatedBarsStep, WholeBarsStep, type MixedBarsState, type RepeatedBarsState, type WholeBarsState } from "./math/MixedBars";
import { DecimalColumnsStep, type DecimalColumnsState } from "./math/DecimalColumns";
import { PercentWholeStep, type PercentWholeState } from "./math/PercentWholeBar";
import { CutPercentStep, type CutPercentState } from "./math/CutPercentBar";
import { RisePercentStep, type RisePercentState } from "./math/RisePercentBar";
import { PerimeterSideStep, type PerimeterSideState } from "./math/PerimeterSideFigure";
import { AreaSideStep, type AreaSideState } from "./math/AreaSideFigure";
import { BoxHeightStep, type BoxHeightState } from "./math/BoxHeightFigure";
import { MeanMissingStep, type MeanMissingState } from "./math/MeanMissingFigure";
import { TimeLadderStep, stepValues, type TimeLadderState } from "./math/TimeLadder";
import { RoundingLineStep, type RoundingLineState } from "./math/RoundingLine";
import { NumberLineStep, type NumberLineState } from "./math/NumberLine";
import { BalanceScale, SharingScale } from "./math/BalanceScale";
import { describeSharing } from "./math/SharingExplorer";
import { describeTwoStep } from "./math/TwoStepExplorer";
import { describeBothSides } from "./math/BothSidesExplorer";

export interface StepPanelProps {
  kind: StepKind;
  instance: InstanceDto;
  steps: StepDto[];
  currentIndex: number;
  lang: Lang;
  onNext(): void;
}

export function StepPanel({ kind, instance, steps, currentIndex, lang, onNext }: StepPanelProps) {
  const representation = kind === "help" ? instance.representations.help[0] : instance.representations.explanation[0];
  const step = currentIndex >= 0 ? steps[currentIndex] : undefined;
  const count = steps[0]?.count;
  const atEnd = step !== undefined && count !== undefined && step.index >= count - 1;
  const visual = (step?.visual ?? {}) as Record<string, unknown>;
  const revealed = steps.some((s) => s.reveals);
  return (
    <section
      className="mkx-step-panel"
      aria-label={translate(lang, kind === "help" ? "a11y.helpRegion" : "a11y.explanationRegion")}
      data-testid={`${kind}-panel`}
    >
      {representation === "time-ladder" ? (
        <TimeLadderStep a={instance.a} b={instance.b} c={instance.c} state={visual as TimeLadderState} lang={lang} />
      ) : representation === "angle-figure" ? (
        <AngleStep a={instance.a} b={instance.b} c={instance.c} state={visual as AngleState} lang={lang} />
      ) : representation === "mean-missing-bars" ? (
        <MeanMissingStep a={instance.a} b={instance.b} c={instance.c} state={visual as MeanMissingState} lang={lang} />
      ) : representation === "mean-bars" ? (
        <MeanStep a={instance.a} b={instance.b} c={instance.c} state={visual as MeanState} lang={lang} />
      ) : representation === "cuboid-layers" ? (
        <CuboidStep a={instance.a} b={instance.b} c={instance.c} state={visual as CuboidState} lang={lang} />
      ) : representation === "cuboid-faces" ? (
        <SurfaceStep a={instance.a} b={instance.b} c={instance.c} state={visual as SurfaceState} lang={lang} />
      ) : representation === "box-height-layers" ? (
        <BoxHeightStep a={instance.a} b={instance.b} c={instance.c} state={visual as BoxHeightState} lang={lang} />
      ) : representation === "area-side-grid" ? (
        <AreaSideStep a={instance.a} b={instance.b} state={visual as AreaSideState} lang={lang} />
      ) : representation === "perimeter-side-figure" ? (
        <PerimeterSideStep a={instance.a} b={instance.b} state={visual as PerimeterSideState} lang={lang} />
      ) : representation === "discount-bar" ? (
        <DiscountStep a={instance.a} b={instance.b} state={visual as DiscountState} lang={lang} />
      ) : representation === "markup-bar" ? (
        <MarkupStep a={instance.a} b={instance.b} state={visual as MarkupState} lang={lang} />
      ) : representation === "distance-bar" ? (
        <DistanceStep a={instance.a} b={instance.b} state={visual as DistanceState} lang={lang} />
      ) : representation === "slope-grid" ? (
        <SlopeStep a={instance.a} b={instance.b} c={instance.c ?? 0} d={instance.d ?? 0} state={visual as SlopeState} lang={lang} />
      ) : representation === "intercept-grid" ? (
        <InterceptStep a={instance.a} b={instance.b} c={instance.c ?? 0} d={instance.d ?? 0} state={visual as InterceptState} lang={lang} />
      ) : representation === "range-line" ? (
        <DataRangeStep a={instance.a} b={instance.b} c={instance.c ?? 0} d={instance.d ?? 0} state={visual as DataRangeState} lang={lang} />
      ) : representation === "sequence-steps" ? (
        <NumberSequenceStep a={instance.a} b={instance.b} c={instance.c ?? 0} d={instance.d ?? 0} state={visual as NumberSequenceState} lang={lang} />
      ) : representation === "median-line" ? (
        <MedianStep a={instance.a} b={instance.b} c={instance.c ?? 0} d={instance.d ?? 0} state={visual as MedianState} lang={lang} />
      ) : representation === "find-percent-bar" ? (
        <FindPercentStep a={instance.a} b={instance.b} state={visual as FindPercentState} lang={lang} />
      ) : representation === "probability-balls" ? (
        <ProbabilityStep a={instance.a} b={instance.b} state={visual as ProbabilityState} lang={lang} />
      ) : representation === "percent-whole-bar" ? (
        <PercentWholeStep a={instance.a} b={instance.b} state={visual as PercentWholeState} lang={lang} />
      ) : representation === "cut-percent-bar" ? (
        <CutPercentStep a={instance.a} b={instance.b} state={visual as CutPercentState} lang={lang} />
      ) : representation === "rise-percent-bar" ? (
        <RisePercentStep a={instance.a} b={instance.b} state={visual as RisePercentState} lang={lang} />
      ) : representation === "ratio-bar" ? (
        <RatioStep a={instance.a} b={instance.b} c={instance.c} state={visual as RatioState} lang={lang} />
      ) : representation === "rate-table" ? (
        <RateStep a={instance.a} b={instance.b} c={instance.c} state={visual as RateState} lang={lang} />
      ) : representation === "triangle-half" ? (
        <TriangleAreaStep a={instance.a} b={instance.b} state={visual as TriangleAreaState} lang={lang} />
      ) : representation === "parallelogram-move" ? (
        <ParallelogramAreaStep a={instance.a} b={instance.b} state={visual as ParallelogramAreaState} lang={lang} />
      ) : representation === "circle-sectors" ? (
        <CircleAreaStep a={instance.a} b={instance.b} state={visual as CircleAreaState} lang={lang} />
      ) : representation === "circle-measure" ? (
        <CircleMeasureStep a={instance.a} b={instance.b} state={visual as CircleMeasureState} lang={lang} />
      ) : representation === "cylinder-base" ? (
        <CylinderStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as CylinderState} lang={lang} />
      ) : representation === "road-hours" ? (
        <TravelStep a={instance.a} b={instance.b} state={visual as TravelState} lang={lang} />
      ) : representation === "road-speed" ? (
        <TravelSpeedStep a={instance.a} b={instance.b} state={visual as TravelSpeedState} lang={lang} />
      ) : representation === "scale-ruler" ? (
        <MapScaleStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as MapScaleState} lang={lang} />
      ) : representation === "interest-bar" ? (
        <InterestStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as InterestState} lang={lang} />
      ) : representation === "choice-grid" ? (
        <ChoiceStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as ChoiceState} lang={lang} />
      ) : representation === "factor-rows" ? (
        <PowerRuleStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as PowerRuleState} lang={lang} />
      ) : representation === "tens-ladder" ? (
        <StandardFormStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as StandardFormState} lang={lang} />
      ) : representation === "x-tiles" ? (
        <LikeTermsStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as LikeTermsState} lang={lang} />
      ) : representation === "bracket-box" ? (
        <BracketBoxStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as BracketBoxState} lang={lang} />
      ) : representation === "factor-box" ? (
        <FactorBoxStep a={instance.a} b={instance.b} state={visual as FactorBoxState} lang={lang} />
      ) : representation === "growth-bar" ? (
        <GrowthStep a={instance.a} b={instance.b} state={visual as GrowthState} lang={lang} />
      ) : representation === "growth-years" ? (
        <GrowthYearsStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as GrowthYearsState} lang={lang} />
      ) : representation === "equation-columns" ? (
        <EquationPairStep a={instance.a} b={instance.b} c={instance.c ?? 0} d={instance.d ?? 0} state={visual as EquationPairState} lang={lang} />
      ) : representation === "counters-crossed" ? (
        <TakeAwayStep a={instance.a} b={instance.b} state={visual as TakeAwayState} lang={lang} />
      ) : representation === "tens-and-ones" ? (
        <TwoDigitSumStep a={instance.a} b={instance.b} state={visual as TwoDigitSumState} lang={lang} />
      ) : representation === "jumps-back" ? (
        <TwoDigitDifferenceStep a={instance.a} b={instance.b} state={visual as TwoDigitDifferenceState} lang={lang} />
      ) : representation === "split-rectangle" ? (
        <TwoDigitProductStep a={instance.a} b={instance.b} state={visual as TwoDigitProductState} lang={lang} />
      ) : representation === "remainder-bar" ? (
        <RemainderStep a={instance.a} b={instance.b} state={visual as RemainderState} lang={lang} />
      ) : representation === "split-quotient" ? (
        <TwoDigitQuotientStep a={instance.a} b={instance.b} state={visual as TwoDigitQuotientState} lang={lang} />
      ) : representation === "similar-pair" ? (
        <SimilarStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as SimilarState} lang={lang} />
      ) : representation === "four-parts" ? (
        <LongProductStep a={instance.a} b={instance.b} state={visual as LongProductState} lang={lang} />
      ) : representation === "draws-bar" ? (
        <ExpectedStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as ExpectedState} lang={lang} />
      ) : representation === "polygon-fan" ? (
        <PolygonStep a={instance.a} b={instance.b} state={visual as PolygonState} lang={lang} />
      ) : representation === "speed-table" ? (
        <SpeedStep a={instance.a} b={instance.b} state={visual as SpeedState} lang={lang} />
      ) : representation === "line-axes" ? (
        <LineZeroStep a={instance.a} b={instance.b} state={visual as LineZeroState} lang={lang} />
      ) : representation === "area-grid" ? (
        <AreaUnitStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as AreaUnitState} lang={lang} />
      ) : representation === "pyramid-box" ? (
        <PyramidStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as PyramidState} lang={lang} />
      ) : representation === "circle-unroll" ? (
        <CircleStep a={instance.a} b={instance.b} state={visual as CircleState} lang={lang} />
      ) : representation === "trapezoid-double" ? (
        <TrapezoidAreaStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as TrapezoidAreaState} lang={lang} />
      ) : representation === "substitute-steps" ? (
        <SubstitutionStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as SubstitutionState} lang={lang} />
      ) : representation === "unit-ladder" || representation === "volume-ladder" || representation === "mass-ladder" ? (
        <UnitLadderStep a={instance.a} b={instance.b} c={instance.c} state={visual as UnitLadderState} lang={lang} kind={representation === "volume-ladder" ? "volume" : representation === "mass-ladder" ? "mass" : "length"} />
      ) : representation === "place-table" ? (
        <PlaceTableStep a={instance.a} c={instance.c} state={visual as PlaceTableState} lang={lang} />
      ) : representation === "rounding-line" || representation === "rounding-line-decimal" ? (
        <RoundingLineStep form={representation === "rounding-line" ? "round" : "decimal-round"} a={instance.a} b={instance.b} state={visual as RoundingLineState} lang={lang} />
      ) : representation === "common-lists" && isCommonForm(instance.form) ? (
        <CommonListsStep form={instance.form} a={instance.a} b={instance.b} state={visual as CommonListsState} lang={lang} />
      ) : representation === "order-steps" && isOrderForm(instance.form) ? (
        <OrderStepsStep form={instance.form} a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as OrderStepsState} lang={lang} />
      ) : representation === "inverse-steps" ? (
        <InverseStepsStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as InverseStepsState} lang={lang} />
      ) : representation === "decimal-columns" ? (
        <DecimalColumnsStep form={instance.form === "decimal-difference" ? instance.form : "decimal-sum"} a={instance.a} b={instance.b} state={visual as DecimalColumnsState} lang={lang} />
      ) : representation === "decimal-area" ? (
        <DecimalAreaStep a={instance.a} b={instance.b} state={visual as DecimalAreaState} lang={lang} />
      ) : representation === "place-shift" || representation === "place-shift-right" ? (
        <PlaceShiftStep form={representation === "place-shift" ? "decimal-shift" : "place-quotient"} a={instance.a} b={instance.b} state={visual as PlaceShiftState} lang={lang} />
      ) : representation === "decimal-bar" ? (
        <DecimalBarStep a={instance.a} b={instance.b} state={visual as DecimalBarState} lang={lang} />
      ) : representation === "decimal-square" ? (
        <DecimalSquareStep a={instance.a} b={instance.b} state={visual as DecimalSquareState} lang={lang} />
      ) : representation === "place-square" ? (
        <PlaceSquareStep a={instance.a} b={instance.b} state={visual as PlaceSquareState} lang={lang} />
      ) : representation === "mixed-bars" ? (
        <MixedBarsStep a={instance.a} b={instance.b} c={instance.c ?? 2} state={visual as MixedBarsState} lang={lang} />
      ) : representation === "joined-bar" ? (
        <JoinedBarStep a={instance.a} b={instance.b} state={visual as JoinedBarState} lang={lang} />
      ) : representation === "repeated-bars" ? (
        <RepeatedBarsStep a={instance.a} b={instance.b} c={instance.c ?? 2} state={visual as RepeatedBarsState} lang={lang} />
      ) : representation === "fit-bar" ? (
        <FitBarStep a={instance.a} b={instance.b} c={instance.c ?? 2} state={visual as FitBarState} lang={lang} />
      ) : representation === "shared-grid" ? (
        <SharedGridStep a={instance.a} b={instance.b} c={instance.c ?? 2} state={visual as SharedGridState} lang={lang} />
      ) : representation === "whole-bars" ? (
        <WholeBarsStep a={instance.a} b={instance.b} state={visual as WholeBarsState} lang={lang} />
      ) : representation === "quotient-bars" ? (
        <QuotientBarsStep a={instance.a} b={instance.b} c={instance.c ?? 1} d={instance.d ?? 2} state={visual as QuotientBarsState} lang={lang} />
      ) : representation === "product-grid" ? (
        <ProductGridStep a={instance.a} b={instance.b} c={instance.c ?? 1} d={instance.d ?? 2} state={visual as ProductGridState} lang={lang} />
      ) : representation === "common-parts" ? (
        <CommonPartsStep a={instance.a} b={instance.b} c={instance.c ?? 1} d={instance.d ?? 2} state={visual as CommonPartsState} lang={lang} />
      ) : representation?.startsWith("fraction-") ? (
        <FractionStep representation={representation} a={instance.a} b={instance.b} c={instance.c} state={visual as FractionState} lang={lang} />
      ) : representation !== undefined && isShareFigure(representation) ? (
        <ShareStep representation={representation} a={instance.a} b={instance.b} c={instance.c} state={visual as ShareState} lang={lang} />
      ) : representation !== undefined && isPowerFigure(representation) ? (
        <PowerStep representation={representation} form={instance.form ?? "addition"} a={instance.a} b={instance.b} state={visual as PowerState} lang={lang} />
      ) : representation !== undefined && isMultiplicationFigure(representation) ? (
        <MultiplicationStep representation={representation} form={instance.form ?? "addition"} a={instance.a} b={instance.b} state={visual as MultiplicationState} lang={lang} />
      ) : representation !== undefined && isSignedFigure(representation) ? (
        <SignedStep representation={representation} form={instance.form ?? "addition"} a={instance.a} b={instance.b} state={visual as SignedState} lang={lang} />
      ) : representation !== undefined && isShapeFigure(representation) ? (
        <ShapeStep representation={representation} a={instance.a} b={instance.b} c={instance.c} d={instance.d} state={visual as ShapeState} lang={lang} measure={measureOf(instance.form)} />
      ) : representation === "number-line" ? (
        <NumberLineStep a={instance.a} state={visual as NumberLineState} lang={lang} />
      ) : representation === "balance-both-sides" ? (
        <BothSidesStep a={instance.a} b={instance.b} c={instance.c ?? 0} d={instance.d ?? 0} state={visual as BothSidesStepState} lang={lang} />
      ) : representation === "balance-two-step" ? (
        <TwoStepStep a={instance.a} b={instance.b} c={instance.c ?? 0} state={visual as TwoStepStepState} lang={lang} />
      ) : representation === "balance-sharing" ? (
        <SharingStep a={instance.a} b={instance.b} state={visual as SharingStepState} lang={lang} />
      ) : representation === "balance" ? (
        <BalanceStep a={instance.a} b={instance.b} state={visual as BalanceStepState} lang={lang} />
      ) : representation === "ten-frame" ? (
        <TenFrameStep a={instance.a} b={instance.b} state={visual as TenFrameStepState} lang={lang} />
      ) : representation === "make-ten" ? (
        <MakeTen a={instance.a} b={instance.b} state={visual as MakeTenState} lang={lang} />
      ) : (
        <Groups a={instance.a} b={instance.b} state={visual as GroupsState} lang={lang} />
      )}
      {/* Always there, so each step is announced: the focus stays on "Next step" (T098). */}
      <div aria-live="polite">
        {step ? (
          <Paragraph data-testid={`${kind}-step-text`}>
            <span className="mkx-step-count">{translate(lang, "practice.stepOf", { n: step.index + 1, count: step.count })}</span>{" "}
            <FractionText text={translateCode(lang, "explain", step.text.code, stepValues(lang, step.text.code, step.text.values))} lang={lang} />
          </Paragraph>
        ) : null}
      </div>
      {revealed ? (
        <Paragraph role="status" data-testid={`${kind}-revealed`}>
          {translate(lang, "practice.answerShown")}
        </Paragraph>
      ) : null}
      {!atEnd ? (
        <Button variant="secondary" data-size="md" className="mkx-target" onClick={onNext} data-testid={`${kind}-next`}>
          {translate(lang, "practice.nextStep")}
        </Button>
      ) : null}
    </section>
  );
}

/** A balance help or explanation step (specs/009 FR-004): the service's weights per pan and the weights marked to take off. */
interface BalanceStepState {
  left?: number;
  right?: number;
  marked?: number;
}

function BalanceStep({ a, b, state, lang }: { a: number; b: number; state: BalanceStepState; lang: Lang }) {
  const left = state.left ?? a;
  const right = state.right ?? b;
  const marked = state.marked ?? 0;
  const pans = translate(lang, left === 0 ? "lesson.balancePansAlone" : "lesson.balancePans", { left, right });
  const label = [pans, translate(lang, "lesson.balanceLevel"), marked > 0 ? translate(lang, "a11y.balanceMarked", { n: marked }) : ""].filter(Boolean).join(" ");
  return (
    <div className="mkx-balance" data-testid="balance-step" data-marked={marked}>
      <BalanceScale a={a} b={b} left={left} right={right} tilt="balanced" marked={marked} label={label} />
    </div>
  );
}

/** A sharing help or explanation step (specs/010): weights per group, weights not shared, the group places, and kept. */
/** A two-step help or explanation step (specs/011 FR-004): the service's loose weights, groups, and kept state. */
interface TwoStepStepState {
  left?: number;
  right?: number;
  each?: number;
  loose?: number;
  kept?: boolean;
  groups?: boolean;
}

function TwoStepStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: TwoStepStepState; lang: Lang }) {
  const shown = { left: state.left ?? c, right: state.right ?? b, each: state.each ?? 0, loose: state.loose ?? b, kept: state.kept ?? false };
  const { pans } = describeTwoStep(shown, { a, c, b }, lang);
  return (
    <div className="mkx-balance" data-testid="two-step-step" data-groups={state.groups ?? false}>
      <SharingScale a={a} b={b} each={shown.each} loose={shown.loose} kept={shown.kept} groups={state.groups ?? false} addend={{ total: c, remaining: shown.left }} label={`${pans} ${translate(lang, "lesson.balanceLevel")}`} />
    </div>
  );
}

/** A both-sides help or explanation step (specs/012 FR-004): the service's boxes on each pan, loose weights, groups, and kept state. */
interface BothSidesStepState {
  boxes?: number;
  leftBoxes?: number;
  rightBoxes?: number;
  left?: number;
  right?: number;
  each?: number;
  loose?: number;
  kept?: boolean;
  groups?: boolean;
}

function BothSidesStep({ a, b, c, d, state, lang }: { a: number; b: number; c: number; d: number; state: BothSidesStepState; lang: Lang }) {
  const shown = {
    leftBoxes: state.leftBoxes ?? a,
    rightBoxes: state.rightBoxes ?? d,
    left: state.left ?? c,
    right: state.right ?? b,
    each: state.each ?? 0,
    loose: state.loose ?? b,
    kept: state.kept ?? false,
  };
  const { pans } = describeBothSides(shown, { a, c, d, b }, lang);
  return (
    <div className="mkx-balance" data-testid="both-sides-step" data-groups={state.groups ?? false}>
      <SharingScale
        a={state.boxes ?? a - d}
        b={b}
        each={shown.each}
        loose={shown.loose}
        kept={shown.kept}
        groups={state.groups ?? false}
        addend={{ total: c, remaining: shown.left }}
        moved={{ total: d, remaining: shown.rightBoxes }}
        label={`${pans} ${translate(lang, "lesson.balanceLevel")}`}
      />
    </div>
  );
}

interface SharingStepState {
  each?: number;
  loose?: number;
  kept?: boolean;
  groups?: boolean;
}

function SharingStep({ a, b, state, lang }: { a: number; b: number; state: SharingStepState; lang: Lang }) {
  const each = state.each ?? 0;
  const loose = state.loose ?? b;
  const kept = state.kept ?? false;
  const { pans } = describeSharing({ each, loose, kept }, a, b, lang);
  return (
    <div className="mkx-balance" data-testid="sharing-step" data-groups={state.groups ?? false}>
      <SharingScale a={a} b={b} each={each} loose={loose} kept={kept} groups={state.groups ?? false} label={`${pans} ${translate(lang, "lesson.balanceLevel")}`} />
    </div>
  );
}

/**
 * A ten-frame help or explanation step (specs/014 FR-002): the service's cells, the part a and the spaces it fills.
 * The frame's label names a only, never how many spaces are empty: only the last step's text names the missing part.
 */
interface TenFrameStepState {
  frame?: Cell[];
}

function TenFrameStep({ a, b, state, lang }: { a: number; b: number; state: TenFrameStepState; lang: Lang }) {
  const cells: Cell[] = state.frame ?? Array.from({ length: b }, (_, i) => (i < a ? "a" : "empty"));
  const label = translate(lang, cells.includes("b") ? "a11y.frameFilledUp" : "a11y.frameStart", { a });
  return (
    <div className="mkx-ten-frame-step" data-testid="ten-frame-step">
      <TenFrame cells={cells} lang={lang} label={label} />
    </div>
  );
}
