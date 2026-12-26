// A lesson's step-through make-ten, groups, number-line (specs/015), fraction (specs/016), percent (specs/017), shape (specs/018), power, root, and triangle (specs/019), multiplication and division (specs/020), or negative-number product and division (specs/021) visual for authored values (specs/003 FR-008). The steps come from the
// service's step models, the same as a question's explanation; picture, step count, and sentence change together,
// backwards and forwards. The total appears only on the step that shows it.
import { useEffect, useState } from "react";
import { Button, Paragraph } from "@digdir/designsystemet-react";
import type { PracticeApi, VisualStepsDto } from "../../api/types";
import { translate, translateCode, type Lang } from "../../i18n";
import { Groups, type GroupsState } from "./Counters";
import { FractionText } from "./Fraction";
import { CommonPartsStep, FractionStep, type CommonPartsState, type FractionState } from "./FractionFigures";
import { ShareStep, isShareFigure, type ShareState } from "./PercentFigures";
import { ShapeStep, isShapeFigure, measureOf, type ShapeState } from "./ShapeFigures";
import { PowerStep, isPowerFigure, type PowerState } from "./PowerFigures";
import { MultiplicationStep, isMultiplicationFigure, type MultiplicationState } from "./MultiplicationFigures";
import { SignedStep, isSignedFigure, type SignedState } from "./SignedFigures";
import { InverseStepsStep, type InverseStepsState } from "./EquationSteps";
import { OrderStepsStep, isOrderForm, type OrderStepsState } from "./OrderSteps";
import { CommonListsStep, isCommonForm, type CommonListsState } from "./CommonLists";
import { PlaceTableStep, type PlaceTableState } from "./PlaceTable";
import { UnitLadderStep, type UnitLadderState } from "./UnitLadder";
import { AngleStep, type AngleState } from "./AngleFigure";
import { MeanStep, type MeanState } from "./MeanBars";
import { CuboidStep, SurfaceStep, type CuboidState, type SurfaceState } from "./CuboidFigure";
import { TriangleAreaStep, type TriangleAreaState } from "./TriangleAreaFigure";
import { ParallelogramAreaStep, type ParallelogramAreaState } from "./ParallelogramAreaFigure";
import { CircleAreaStep, type CircleAreaState } from "./CircleAreaFigure";
import { CircleMeasureStep, type CircleMeasureState } from "./CircleMeasureFigure";
import { CylinderStep, type CylinderState } from "./CylinderFigure";
import { TravelStep, type TravelState } from "./TravelRoad";
import { TravelSpeedStep, type TravelSpeedState } from "./TravelRoad";
import { MapScaleStep, type MapScaleState } from "./MapScaleFigure";
import { InterestStep, type InterestState } from "./InterestBar";
import { ChoiceStep, type ChoiceState } from "./ChoiceGrid";
import { PowerRuleStep, type PowerRuleState } from "./FactorRows";
import { StandardFormStep, type StandardFormState } from "./TensLadder";
import { LikeTermsStep, type LikeTermsState } from "./XTiles";
import { BracketBoxStep, type BracketBoxState } from "./BracketBox";
import { FactorBoxStep, type FactorBoxState } from "./FactorBox";
import { GrowthStep, type GrowthState } from "./GrowthBar";
import { GrowthYearsStep, type GrowthYearsState } from "./GrowthYears";
import { EquationPairStep, type EquationPairState } from "./EquationPair";
import { TakeAwayStep, type TakeAwayState } from "./TakeAway";
import { TwoDigitSumStep, type TwoDigitSumState } from "./TwoDigitSum";
import { TwoDigitDifferenceStep, type TwoDigitDifferenceState } from "./TwoDigitDifference";
import { TwoDigitProductStep, type TwoDigitProductState } from "./TwoDigitProduct";
import { RemainderStep, type RemainderState } from "./RemainderBar";
import { TwoDigitQuotientStep, type TwoDigitQuotientState } from "./TwoDigitQuotient";
import { SimilarStep, type SimilarState } from "./SimilarTriangles";
import { LongProductStep, type LongProductState } from "./LongProduct";
import { ExpectedStep, type ExpectedState } from "./ExpectedCount";
import { PolygonStep, type PolygonState } from "./PolygonFan";
import { SpeedStep, type SpeedState } from "./SpeedTable";
import { LineZeroStep, type LineZeroState } from "./LineZero";
import { AreaUnitStep, type AreaUnitState } from "./AreaUnitGrid";
import { PyramidStep, type PyramidState } from "./PyramidFigure";
import { CircleStep, type CircleState } from "./CircleFigure";
import { TrapezoidAreaStep, type TrapezoidAreaState } from "./TrapezoidAreaFigure";
import { SubstitutionStep, type SubstitutionState } from "./SubstitutionFigure";
import { RateStep, type RateState } from "./RateTable";
import { RatioStep, type RatioState } from "./RatioBar";
import { DiscountStep, type DiscountState } from "./DiscountBar";
import { MarkupStep, type MarkupState } from "./MarkupBar";
import { DistanceStep, type DistanceState } from "./DistanceBar";
import { SlopeStep, type SlopeState } from "./SlopeGrid";
import { InterceptStep, type InterceptState } from "./InterceptGrid";
import { DataRangeStep, type DataRangeState } from "./RangeLine";
import { NumberSequenceStep, type NumberSequenceState } from "./SequenceSteps";
import { MedianStep, type MedianState } from "./MedianLine";
import { FindPercentStep, type FindPercentState } from "./FindPercentBar";
import { ProbabilityStep, type ProbabilityState } from "./ProbabilityBalls";
import { ProductGridStep, type ProductGridState } from "./ProductGrid";
import { SharedGridStep, type SharedGridState } from "./SharedGrid";
import { QuotientBarsStep, type QuotientBarsState } from "./QuotientBars";
import { DecimalAreaStep, type DecimalAreaState } from "./DecimalArea";
import { PlaceShiftStep, type PlaceShiftState } from "./PlaceShift";
import { DecimalBarStep, type DecimalBarState } from "./DecimalBar";
import { FitBarStep, type FitBarState } from "./FitBar";
import { DecimalSquareStep, type DecimalSquareState } from "./DecimalSquare";
import { PlaceSquareStep, type PlaceSquareState } from "./PlaceSquare";
import { JoinedBarStep, type JoinedBarState } from "./JoinedBar";
import { MixedBarsStep, RepeatedBarsStep, WholeBarsStep, type MixedBarsState, type RepeatedBarsState, type WholeBarsState } from "./MixedBars";
import { DecimalColumnsStep, type DecimalColumnsState } from "./DecimalColumns";
import { PercentWholeStep, type PercentWholeState } from "./PercentWholeBar";
import { CutPercentStep, type CutPercentState } from "./CutPercentBar";
import { RisePercentStep, type RisePercentState } from "./RisePercentBar";
import { PerimeterSideStep, type PerimeterSideState } from "./PerimeterSideFigure";
import { AreaSideStep, type AreaSideState } from "./AreaSideFigure";
import { BoxHeightStep, type BoxHeightState } from "./BoxHeightFigure";
import { MeanMissingStep, type MeanMissingState } from "./MeanMissingFigure";
import { TimeLadderStep, stepValues, type TimeLadderState } from "./TimeLadder";
import { RoundingLineStep, type RoundingLineState } from "./RoundingLine";
import { NumberLineStep, type NumberLineState } from "./NumberLine";
import { MakeTen, type MakeTenState } from "./MakeTen";

export type StepVisualType = "make-ten" | "groups" | "number-line-sum" | "number-line-difference" | "equal-fraction" | "fraction-sum" | "fraction-difference" | "fraction-of" | "fraction-percent" | "percent-of" | "grid-perimeter" | "side-perimeter" | "grid-area" | "side-area" | "l-area" | "l-perimeter" | "square-number" | "power" | "square-root" | "hypotenuse" | "leg" | "groups-of" | "times" | "quotient" | "signed-product" | "signed-quotient" | "unlike-fraction-sum" | "unlike-fraction-difference" | "fraction-product" | "fraction-quotient" | "decimal-sum" | "decimal-difference" | "decimal-product" | "decimal-quotient" | "decimal-shift" | "place-quotient" | "decimal-round" | "fraction-decimal" | "decimal-fraction" | "mixed-fraction" | "fraction-mixed" | "simplify-fraction" | "fraction-times" | "fraction-share" | "whole-by-fraction" | "signed-equation" | "plus-times" | "minus-times" | "brackets-times" | "common-factor" | "common-multiple" | "round" | "place-value" | "length-unit" | "time-unit" | "volume-unit" | "mass-unit" | "missing-angle" | "mean" | "cuboid-volume" | "cuboid-surface" | "triangle-area" | "parallelogram-area" | "trapezoid-area" | "circle-circumference" | "pyramid-volume" | "area-unit" | "line-zero" | "speed-unit" | "polygon-angles" | "expected-count" | "long-product" | "similar-triangles" | "two-digit-quotient" | "division-remainder" | "two-digit-product" | "two-digit-difference" | "two-digit-sum" | "take-away" | "equation-pair" | "repeated-growth" | "growth-factor" | "factor-out" | "expand-brackets" | "like-terms" | "standard-form" | "power-rule" | "combinations" | "simple-interest" | "map-scale" | "travel-speed" | "travel-time" | "cylinder-volume" | "circle-diameter" | "circle-area" | "substitution" | "unit-rate" | "ratio-share" | "discount" | "markup" | "distance" | "slope" | "intercept" | "range" | "sequence" | "median" | "find-percent" | "probability" | "percent-whole" | "cut-percent" | "rise-percent" | "perimeter-side" | "area-side" | "box-height" | "mean-missing";

export function StepVisual({ type, a, b, c, d, lang, api }: { type: StepVisualType; a: number; b: number; c?: number; d?: number; lang: Lang; api: PracticeApi }) {
  const [model, setModel] = useState<VisualStepsDto | null>(null);
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [index, setIndex] = useState(0);

  useEffect(() => {
    let cancelled = false;
    setFailed(false);
    api
      .getVisualSteps(type, a, b, c, d)
      .then((m) => !cancelled && setModel(m))
      .catch(() => !cancelled && setFailed(true));
    return () => {
      cancelled = true;
    };
  }, [api, type, a, b, c, d, attempt]);

  if (failed) {
    return (
      <div className="mkx-placeholder" role="alert" data-testid="visual-failed">
        <Paragraph>{translate(lang, "lesson.visualFailed")}</Paragraph>
        <Button variant="secondary" data-size="sm" className="mkx-target" onClick={() => setAttempt((n) => n + 1)}>
          {translate(lang, "lesson.retry")}
        </Button>
      </div>
    );
  }
  const step = model?.steps[index];
  if (!model || !step) return <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>;

  const visual = step.visual as Record<string, unknown>;
  return (
    <section className="mkx-step-panel" aria-label={translate(lang, "a11y.explanationRegion")} data-testid={`step-visual-${type}`}>
      {type === "make-ten" ? (
        <MakeTen a={a} b={b} state={visual as MakeTenState} lang={lang} />
      ) : type === "groups" ? (
        <Groups a={a} b={b} state={visual as GroupsState} lang={lang} />
      ) : step.representation === "time-ladder" ? (
        <TimeLadderStep a={a} b={b} c={c} state={visual as TimeLadderState} lang={lang} />
      ) : step.representation === "angle-figure" ? (
        <AngleStep a={a} b={b} c={c} state={visual as AngleState} lang={lang} />
      ) : step.representation === "mean-missing-bars" ? (
        <MeanMissingStep a={a} b={b} c={c} state={visual as MeanMissingState} lang={lang} />
      ) : step.representation === "mean-bars" ? (
        <MeanStep a={a} b={b} c={c} state={visual as MeanState} lang={lang} />
      ) : step.representation === "cuboid-layers" ? (
        <CuboidStep a={a} b={b} c={c} state={visual as CuboidState} lang={lang} />
      ) : step.representation === "cuboid-faces" ? (
        <SurfaceStep a={a} b={b} c={c} state={visual as SurfaceState} lang={lang} />
      ) : step.representation === "box-height-layers" ? (
        <BoxHeightStep a={a} b={b} c={c} state={visual as BoxHeightState} lang={lang} />
      ) : step.representation === "area-side-grid" ? (
        <AreaSideStep a={a} b={b} state={visual as AreaSideState} lang={lang} />
      ) : step.representation === "perimeter-side-figure" ? (
        <PerimeterSideStep a={a} b={b} state={visual as PerimeterSideState} lang={lang} />
      ) : step.representation === "discount-bar" ? (
        <DiscountStep a={a} b={b} state={visual as DiscountState} lang={lang} />
      ) : step.representation === "markup-bar" ? (
        <MarkupStep a={a} b={b} state={visual as MarkupState} lang={lang} />
      ) : step.representation === "distance-bar" ? (
        <DistanceStep a={a} b={b} state={visual as DistanceState} lang={lang} />
      ) : step.representation === "slope-grid" ? (
        <SlopeStep a={a} b={b} c={c ?? 0} d={d ?? 0} state={visual as SlopeState} lang={lang} />
      ) : step.representation === "intercept-grid" ? (
        <InterceptStep a={a} b={b} c={c ?? 0} d={d ?? 0} state={visual as InterceptState} lang={lang} />
      ) : step.representation === "range-line" ? (
        <DataRangeStep a={a} b={b} c={c ?? 0} d={d ?? 0} state={visual as DataRangeState} lang={lang} />
      ) : step.representation === "sequence-steps" ? (
        <NumberSequenceStep a={a} b={b} c={c ?? 0} d={d ?? 0} state={visual as NumberSequenceState} lang={lang} />
      ) : step.representation === "median-line" ? (
        <MedianStep a={a} b={b} c={c ?? 0} d={d ?? 0} state={visual as MedianState} lang={lang} />
      ) : step.representation === "find-percent-bar" ? (
        <FindPercentStep a={a} b={b} state={visual as FindPercentState} lang={lang} />
      ) : step.representation === "probability-balls" ? (
        <ProbabilityStep a={a} b={b} state={visual as ProbabilityState} lang={lang} />
      ) : step.representation === "percent-whole-bar" ? (
        <PercentWholeStep a={a} b={b} state={visual as PercentWholeState} lang={lang} />
      ) : step.representation === "cut-percent-bar" ? (
        <CutPercentStep a={a} b={b} state={visual as CutPercentState} lang={lang} />
      ) : step.representation === "rise-percent-bar" ? (
        <RisePercentStep a={a} b={b} state={visual as RisePercentState} lang={lang} />
      ) : step.representation === "ratio-bar" ? (
        <RatioStep a={a} b={b} c={c} state={visual as RatioState} lang={lang} />
      ) : step.representation === "rate-table" ? (
        <RateStep a={a} b={b} c={c} state={visual as RateState} lang={lang} />
      ) : step.representation === "triangle-half" ? (
        <TriangleAreaStep a={a} b={b} state={visual as TriangleAreaState} lang={lang} />
      ) : step.representation === "parallelogram-move" ? (
        <ParallelogramAreaStep a={a} b={b} state={visual as ParallelogramAreaState} lang={lang} />
      ) : step.representation === "circle-sectors" ? (
        <CircleAreaStep a={a} b={b} state={visual as CircleAreaState} lang={lang} />
      ) : step.representation === "circle-measure" ? (
        <CircleMeasureStep a={a} b={b} state={visual as CircleMeasureState} lang={lang} />
      ) : step.representation === "cylinder-base" ? (
        <CylinderStep a={a} b={b} c={c ?? 0} state={visual as CylinderState} lang={lang} />
      ) : step.representation === "road-hours" ? (
        <TravelStep a={a} b={b} state={visual as TravelState} lang={lang} />
      ) : step.representation === "road-speed" ? (
        <TravelSpeedStep a={a} b={b} state={visual as TravelSpeedState} lang={lang} />
      ) : step.representation === "scale-ruler" ? (
        <MapScaleStep a={a} b={b} c={c ?? 0} state={visual as MapScaleState} lang={lang} />
      ) : step.representation === "interest-bar" ? (
        <InterestStep a={a} b={b} c={c ?? 0} state={visual as InterestState} lang={lang} />
      ) : step.representation === "choice-grid" ? (
        <ChoiceStep a={a} b={b} c={c ?? 0} state={visual as ChoiceState} lang={lang} />
      ) : step.representation === "factor-rows" ? (
        <PowerRuleStep a={a} b={b} c={c ?? 0} state={visual as PowerRuleState} lang={lang} />
      ) : step.representation === "tens-ladder" ? (
        <StandardFormStep a={a} b={b} c={c ?? 0} state={visual as StandardFormState} lang={lang} />
      ) : step.representation === "x-tiles" ? (
        <LikeTermsStep a={a} b={b} c={c ?? 0} state={visual as LikeTermsState} lang={lang} />
      ) : step.representation === "bracket-box" ? (
        <BracketBoxStep a={a} b={b} c={c ?? 0} state={visual as BracketBoxState} lang={lang} />
      ) : step.representation === "factor-box" ? (
        <FactorBoxStep a={a} b={b} state={visual as FactorBoxState} lang={lang} />
      ) : step.representation === "growth-bar" ? (
        <GrowthStep a={a} b={b} state={visual as GrowthState} lang={lang} />
      ) : step.representation === "growth-years" ? (
        <GrowthYearsStep a={a} b={b} c={c ?? 0} state={visual as GrowthYearsState} lang={lang} />
      ) : step.representation === "equation-columns" ? (
        <EquationPairStep a={a} b={b} c={c ?? 0} d={d ?? 0} state={visual as EquationPairState} lang={lang} />
      ) : step.representation === "counters-crossed" ? (
        <TakeAwayStep a={a} b={b} state={visual as TakeAwayState} lang={lang} />
      ) : step.representation === "tens-and-ones" ? (
        <TwoDigitSumStep a={a} b={b} state={visual as TwoDigitSumState} lang={lang} />
      ) : step.representation === "jumps-back" ? (
        <TwoDigitDifferenceStep a={a} b={b} state={visual as TwoDigitDifferenceState} lang={lang} />
      ) : step.representation === "split-rectangle" ? (
        <TwoDigitProductStep a={a} b={b} state={visual as TwoDigitProductState} lang={lang} />
      ) : step.representation === "remainder-bar" ? (
        <RemainderStep a={a} b={b} state={visual as RemainderState} lang={lang} />
      ) : step.representation === "split-quotient" ? (
        <TwoDigitQuotientStep a={a} b={b} state={visual as TwoDigitQuotientState} lang={lang} />
      ) : step.representation === "similar-pair" ? (
        <SimilarStep a={a} b={b} c={c ?? 0} state={visual as SimilarState} lang={lang} />
      ) : step.representation === "four-parts" ? (
        <LongProductStep a={a} b={b} state={visual as LongProductState} lang={lang} />
      ) : step.representation === "draws-bar" ? (
        <ExpectedStep a={a} b={b} c={c ?? 0} state={visual as ExpectedState} lang={lang} />
      ) : step.representation === "polygon-fan" ? (
        <PolygonStep a={a} b={b} state={visual as PolygonState} lang={lang} />
      ) : step.representation === "speed-table" ? (
        <SpeedStep a={a} b={b} state={visual as SpeedState} lang={lang} />
      ) : step.representation === "line-axes" ? (
        <LineZeroStep a={a} b={b} state={visual as LineZeroState} lang={lang} />
      ) : step.representation === "area-grid" ? (
        <AreaUnitStep a={a} b={b} c={c ?? 0} state={visual as AreaUnitState} lang={lang} />
      ) : step.representation === "pyramid-box" ? (
        <PyramidStep a={a} b={b} c={c ?? 0} state={visual as PyramidState} lang={lang} />
      ) : step.representation === "circle-unroll" ? (
        <CircleStep a={a} b={b} state={visual as CircleState} lang={lang} />
      ) : step.representation === "trapezoid-double" ? (
        <TrapezoidAreaStep a={a} b={b} c={c ?? 0} state={visual as TrapezoidAreaState} lang={lang} />
      ) : step.representation === "substitute-steps" ? (
        <SubstitutionStep a={a} b={b} c={c ?? 0} state={visual as SubstitutionState} lang={lang} />
      ) : step.representation === "unit-ladder" || step.representation === "volume-ladder" || step.representation === "mass-ladder" ? (
        <UnitLadderStep a={a} b={b} c={c} state={visual as UnitLadderState} lang={lang} kind={step.representation === "volume-ladder" ? "volume" : step.representation === "mass-ladder" ? "mass" : "length"} />
      ) : step.representation === "place-table" ? (
        <PlaceTableStep a={a} c={undefined} state={visual as PlaceTableState} lang={lang} />
      ) : step.representation === "rounding-line" || step.representation === "rounding-line-decimal" ? (
        <RoundingLineStep form={step.representation === "rounding-line" ? "round" : "decimal-round"} a={a} b={b} state={visual as RoundingLineState} lang={lang} />
      ) : step.representation === "common-lists" && isCommonForm(type) ? (
        <CommonListsStep form={type} a={a} b={b} state={visual as CommonListsState} lang={lang} />
      ) : step.representation === "order-steps" && isOrderForm(type) ? (
        <OrderStepsStep form={type} a={a} b={b} c={c ?? 0} state={visual as OrderStepsState} lang={lang} />
      ) : step.representation === "inverse-steps" ? (
        <InverseStepsStep a={a} b={b} c={c ?? 0} state={visual as InverseStepsState} lang={lang} />
      ) : step.representation === "decimal-columns" ? (
        <DecimalColumnsStep form={type === "decimal-difference" ? type : "decimal-sum"} a={a} b={b} state={visual as DecimalColumnsState} lang={lang} />
      ) : step.representation === "decimal-area" ? (
        <DecimalAreaStep a={a} b={b} state={visual as DecimalAreaState} lang={lang} />
      ) : step.representation === "place-shift" || step.representation === "place-shift-right" ? (
        <PlaceShiftStep form={step.representation === "place-shift" ? "decimal-shift" : "place-quotient"} a={a} b={b} state={visual as PlaceShiftState} lang={lang} />
      ) : step.representation === "decimal-bar" ? (
        <DecimalBarStep a={a} b={b} state={visual as DecimalBarState} lang={lang} />
      ) : step.representation === "decimal-square" ? (
        <DecimalSquareStep a={a} b={b} state={visual as DecimalSquareState} lang={lang} />
      ) : step.representation === "place-square" ? (
        <PlaceSquareStep a={a} b={b} state={visual as PlaceSquareState} lang={lang} />
      ) : step.representation === "mixed-bars" ? (
        <MixedBarsStep a={a} b={b} c={c ?? 2} state={visual as MixedBarsState} lang={lang} />
      ) : step.representation === "joined-bar" ? (
        <JoinedBarStep a={a} b={b} state={visual as JoinedBarState} lang={lang} />
      ) : step.representation === "repeated-bars" ? (
        <RepeatedBarsStep a={a} b={b} c={c ?? 2} state={visual as RepeatedBarsState} lang={lang} />
      ) : step.representation === "fit-bar" ? (
        <FitBarStep a={a} b={b} c={c ?? 2} state={visual as FitBarState} lang={lang} />
      ) : step.representation === "shared-grid" ? (
        <SharedGridStep a={a} b={b} c={c ?? 2} state={visual as SharedGridState} lang={lang} />
      ) : step.representation === "whole-bars" ? (
        <WholeBarsStep a={a} b={b} state={visual as WholeBarsState} lang={lang} />
      ) : step.representation === "quotient-bars" ? (
        <QuotientBarsStep a={a} b={b} c={c ?? 1} d={d ?? 2} state={visual as QuotientBarsState} lang={lang} />
      ) : step.representation === "product-grid" ? (
        <ProductGridStep a={a} b={b} c={c ?? 1} d={d ?? 2} state={visual as ProductGridState} lang={lang} />
      ) : step.representation === "common-parts" ? (
        <CommonPartsStep a={a} b={b} c={c ?? 1} d={d ?? 2} state={visual as CommonPartsState} lang={lang} />
      ) : step.representation.startsWith("fraction-") ? (
        <FractionStep representation={step.representation} a={a} b={b} c={c} state={visual as FractionState} lang={lang} />
      ) : isShareFigure(step.representation) ? (
        <ShareStep representation={step.representation} a={a} b={b} c={c} state={visual as ShareState} lang={lang} />
      ) : isPowerFigure(step.representation) ? (
        <PowerStep representation={step.representation} form={type} a={a} b={b} state={visual as PowerState} lang={lang} />
      ) : isMultiplicationFigure(step.representation) ? (
        <MultiplicationStep representation={step.representation} form={type} a={a} b={b} state={visual as MultiplicationState} lang={lang} />
      ) : isSignedFigure(step.representation) ? (
        <SignedStep representation={step.representation} form={type === "signed-quotient" ? "signed-quotient" : "signed-product"} a={a} b={b} state={visual as SignedState} lang={lang} />
      ) : isShapeFigure(step.representation) ? (
        <ShapeStep representation={step.representation} a={a} b={b} c={c} d={d} state={visual as ShapeState} lang={lang} measure={measureOf(type)} />
      ) : (
        <NumberLineStep a={a} state={visual as NumberLineState} lang={lang} />
      )}
      <Paragraph aria-live="polite" data-testid="step-visual-text">
        <span className="mkx-step-count">{translate(lang, "practice.stepOf", { n: step.index + 1, count: step.count })}</span>{" "}
        <FractionText text={translateCode(lang, "explain", step.text.code, stepValues(lang, step.text.code, step.text.values))} lang={lang} />
      </Paragraph>
      <div className="mkx-controls">
        <Button variant="secondary" data-size="md" className="mkx-target" disabled={index === 0} onClick={() => setIndex((i) => Math.max(0, i - 1))} data-testid="step-visual-previous">
          {translate(lang, "lesson.previousStep")}
        </Button>
        <Button variant="secondary" data-size="md" className="mkx-target" disabled={index >= model.steps.length - 1} onClick={() => setIndex((i) => Math.min(model.steps.length - 1, i + 1))} data-testid="step-visual-next">
          {translate(lang, "practice.nextStep")}
        </Button>
      </div>
    </section>
  );
}
