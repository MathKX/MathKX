// The question forms whose fakes are TopicFake objects (specs/077). A new topic adds its line here.
import { areaUnit } from "./areaUnitFake";
import { circleArea } from "./circleAreaFake";
import { circleMeasure } from "./circleMeasureFake";
import { combinations } from "./combinationsFake";
import { cylinder } from "./cylinderFake";
import { divisionRemainder } from "./divisionRemainderFake";
import { equationPair } from "./equationPairFake";
import { expandBrackets } from "./expandBracketsFake";
import { expectedCount } from "./expectedCountFake";
import { factorOut } from "./factorOutFake";
import { growthFactor } from "./growthFactorFake";
import { likeTerms } from "./likeTermsFake";
import { lineZero } from "./lineZeroFake";
import { longProduct } from "./longProductFake";
import { mapScale } from "./mapScaleFake";
import { polygonAngles } from "./polygonAnglesFake";
import { powerRule } from "./powerRuleFake";
import { pyramid } from "./pyramidFake";
import { repeatedGrowth } from "./repeatedGrowthFake";
import { similarTriangles } from "./similarTrianglesFake";
import { simpleInterest } from "./simpleInterestFake";
import { speedUnit } from "./speedUnitFake";
import { standardForm } from "./standardFormFake";
import { takeAway } from "./takeAwayFake";
import { travelSpeed } from "./travelSpeedFake";
import { travelTime } from "./travelTimeFake";
import { twoDigitDifference } from "./twoDigitDifferenceFake";
import { twoDigitProduct } from "./twoDigitProductFake";
import { twoDigitQuotient } from "./twoDigitQuotientFake";
import { twoDigitSum } from "./twoDigitSumFake";
import type { TopicFake } from "./topicFake";

export const TOPICS: TopicFake[] = [circleArea, circleMeasure, cylinder, travelTime, travelSpeed, mapScale, simpleInterest, combinations, powerRule, standardForm, likeTerms, expandBrackets, factorOut, growthFactor, repeatedGrowth, equationPair, takeAway, twoDigitSum, twoDigitDifference, twoDigitProduct, divisionRemainder, twoDigitQuotient, similarTriangles, longProduct, expectedCount, polygonAngles, speedUnit, lineZero, areaUnit, pyramid];

export const topicOf = (form: string | undefined) => TOPICS.find((topic) => topic.form === form);
