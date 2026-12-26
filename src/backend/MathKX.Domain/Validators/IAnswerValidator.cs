using MathKX.Domain.Content;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;

namespace MathKX.Domain.Validators;

/// <summary>The question forms practice knows (specs/009 FR-003). A validator decides its instance's form.</summary>
public static class QuestionForms
{
    /// <summary><c>a + b = ?</c>: the answer is the sum.</summary>
    public const string Addition = "addition";

    /// <summary><c>x + a = b</c>: the answer is the unknown addend, <c>b − a</c>.</summary>
    public const string UnknownAddend = "unknown-addend";

    /// <summary><c>ax = b</c>: the answer is the unknown factor, <c>b / a</c> (specs/010).</summary>
    public const string UnknownFactor = "unknown-factor";

    /// <summary><c>ax + c = b</c>: the answer is <c>(b − c) / a</c>, the one form with a third number (specs/011).</summary>
    public const string TwoStep = "two-step";

    /// <summary>
    /// <c>ax + c = dx + b</c>: the answer is <c>(b − c) / (a − d)</c>, the one form with a fourth number, the boxes
    /// <c>d</c> on the right (specs/012).
    /// </summary>
    public const string BothSides = "both-sides";

    /// <summary><c>a + ? = b</c>: the answer is the missing part, <c>b − a</c>; for a number bond to ten, b is 10 (specs/014).</summary>
    public const string MissingPart = "missing-part";

    /// <summary><c>a + b = ?</c> where either number may be negative (specs/015); practice of positive sums keeps <see cref="Addition"/>.</summary>
    public const string IntegerSum = "integer-sum";

    /// <summary><c>a − b = ?</c> where either number may be negative (specs/015).</summary>
    public const string IntegerDifference = "integer-difference";

    /// <summary>A bar with <c>b</c> equal parts, <c>a</c> of them coloured: the answer is the fraction <c>a/b</c> (specs/016).</summary>
    public const string FractionPart = "fraction-part";

    /// <summary>A number line from 0 to 1 in <c>b</c> equal parts with a point after <c>a</c> of them: the answer is <c>a/b</c> (specs/016).</summary>
    public const string FractionPoint = "fraction-point";

    /// <summary><c>a/b = ?/c</c>: the answer is the whole number above the line, <c>a · c / b</c> (specs/016).</summary>
    public const string EqualFraction = "equal-fraction";

    /// <summary><c>a/c + b/c</c>: the answer is the fraction <c>(a + b)/c</c> (specs/016).</summary>
    public const string FractionSum = "fraction-sum";

    /// <summary><c>a/c − b/c</c>: the answer is the fraction <c>(a − b)/c</c> (specs/016).</summary>
    public const string FractionDifference = "fraction-difference";

    /// <summary><c>a/b</c> of <c>c</c>: the answer is the whole number <c>a · c / b</c> (specs/017).</summary>
    public const string FractionOf = "fraction-of";

    /// <summary>A grid of <c>b</c> = 100 squares, <c>a</c> of them coloured: the answer is the percentage, <c>a</c> (specs/017).</summary>
    public const string HundredGrid = "hundred-grid";

    /// <summary><c>a/b = ? %</c>: the answer is <c>100 · a / b</c> (specs/017).</summary>
    public const string FractionPercent = "fraction-percent";

    /// <summary><c>a %</c> of <c>b</c>: the answer is <c>a · b / 100</c> (specs/017).</summary>
    public const string PercentOf = "percent-of";

    /// <summary>A rectangle <c>a</c> by <c>b</c> on a grid: the answer is its perimeter, <c>2(a + b)</c> (specs/018).</summary>
    public const string GridPerimeter = "grid-perimeter";

    /// <summary>A rectangle <c>a</c> cm by <c>b</c> cm: the answer is its perimeter in cm, <c>2(a + b)</c> (specs/018).</summary>
    public const string SidePerimeter = "side-perimeter";

    /// <summary>A rectangle <c>a</c> by <c>b</c> on a grid: the answer is its area in squares, <c>ab</c> (specs/018).</summary>
    public const string GridArea = "grid-area";

    /// <summary>A rectangle <c>a</c> cm by <c>b</c> cm: the answer is its area in cm², <c>ab</c> (specs/018).</summary>
    public const string SideArea = "side-area";

    /// <summary>An L-shape on a grid, <c>a</c> by <c>b</c> with <c>c</c> by <c>d</c> cut away: the answer is its area, <c>ab − cd</c> (specs/018).</summary>
    public const string LArea = "l-area";

    /// <summary>The same L-shape: the answer is its perimeter, <c>2(a + b)</c> (specs/018).</summary>
    public const string LPerimeter = "l-perimeter";

    /// <summary><c>a²</c>, with <c>b</c> = 2: the answer is <c>a · a</c> (specs/019).</summary>
    public const string SquareNumber = "square-number";

    /// <summary><c>a^b</c>: the answer is <c>b</c> factors of <c>a</c> multiplied (specs/019).</summary>
    public const string Power = "power";

    /// <summary><c>√a</c>, with <c>b</c> = 2: the answer is the whole number whose square is <c>a</c> (specs/019).</summary>
    public const string SquareRoot = "square-root";

    /// <summary>A right triangle with short sides <c>a</c> and <c>b</c> in cm: the answer is its hypotenuse, <c>√(a² + b²)</c> (specs/019).</summary>
    public const string Hypotenuse = "hypotenuse";

    /// <summary>A right triangle with short side <c>a</c> and hypotenuse <c>b</c> in cm: the answer is the other short side, <c>√(b² − a²)</c> (specs/019).</summary>
    public const string Leg = "leg";

    /// <summary><c>a</c> equal groups of <c>b</c>, shown as a picture: the answer is <c>a · b</c> (specs/020).</summary>
    public const string GroupsOf = "groups-of";

    /// <summary><c>a · b</c>: the answer is the product, <c>a</c> rows of <c>b</c> (specs/020).</summary>
    public const string Times = "times";

    /// <summary><c>a : b</c>: the answer is the whole number of rows of <c>b</c> that make <c>a</c> (specs/020).</summary>
    public const string Quotient = "quotient";

    /// <summary><c>a · b</c> with at least one negative factor: the answer is the product (specs/021).</summary>
    public const string SignedProduct = "signed-product";

    /// <summary><c>a : b</c> with at least one negative number: the answer is the whole number that times <c>b</c> is <c>a</c> (specs/021).</summary>
    public const string SignedQuotient = "signed-quotient";

    /// <summary><c>a/b + c/d</c> with <c>b ≠ d</c>: the answer is the sum, at most one whole (specs/022).</summary>
    public const string UnlikeFractionSum = "unlike-fraction-sum";

    /// <summary><c>ax + c = b</c> with a negative number in it or its answer: the answer is <c>x</c> (specs/023).</summary>
    public const string SignedEquation = "signed-equation";

    /// <summary><c>a + b · c</c>: multiply before adding (specs/024).</summary>
    public const string PlusTimes = "plus-times";

    /// <summary><c>a − b · c</c>: multiply before subtracting (specs/024).</summary>
    public const string MinusTimes = "minus-times";

    /// <summary><c>(a + b) · c</c>: the brackets first (specs/024).</summary>
    public const string BracketsTimes = "brackets-times";

    /// <summary>The greatest common factor of <c>a</c> and <c>b</c> (specs/025).</summary>
    public const string CommonFactor = "common-factor";

    /// <summary>The least common multiple of <c>a</c> and <c>b</c> (specs/025).</summary>
    public const string CommonMultiple = "common-multiple";

    /// <summary><c>a</c> rounded to the nearest <c>b</c>, ten or hundred (specs/026).</summary>
    public const string Round = "round";

    /// <summary>What the digit <c>c</c> is worth in <c>a</c>, standing in the place <c>b</c> (specs/027).</summary>
    public const string PlaceValue = "place-value";

    /// <summary>The length <c>a</c> in the unit <c>b</c>, written in the unit <c>c</c>, units in millimetres (specs/028).</summary>
    public const string LengthUnit = "length-unit";

    /// <summary>The time <c>a</c> in the unit <c>b</c>, written in the unit <c>c</c>, units in seconds (specs/029).</summary>
    public const string TimeUnit = "time-unit";

    /// <summary>The volume <c>a</c> in the unit <c>b</c>, written in the unit <c>c</c>, units in millilitres (specs/030).</summary>
    public const string VolumeUnit = "volume-unit";

    /// <summary>The mass <c>a</c> in the unit <c>b</c>, written in the unit <c>c</c>, units in grams (specs/031).</summary>
    public const string MassUnit = "mass-unit";

    /// <summary>
    /// The missing angle of a figure <c>c</c>, a line, a triangle, or a point, with the angles <c>a</c> and <c>b</c> given
    /// (specs/032): the answer is the total less <c>a</c> and <c>b</c>.
    /// </summary>
    public const string MissingAngle = "missing-angle";

    /// <summary>The mean of <c>a</c>, <c>b</c>, and <c>c</c> (specs/033): the answer is their sum divided by 3.</summary>
    public const string Mean = "mean";

    /// <summary>The volume of a box <c>a</c> long, <c>b</c> wide, and <c>c</c> high, in cm (specs/034): the answer is <c>a · b · c</c> cm³.</summary>
    public const string CuboidVolume = "cuboid-volume";

    /// <summary>The surface area of a box <c>a</c> long, <c>b</c> wide, and <c>c</c> high, in cm (specs/035): the answer is <c>2 · (a · b + a · c + b · c)</c> cm².</summary>
    public const string CuboidSurface = "cuboid-surface";

    /// <summary>The area of a triangle with base <c>a</c> and height <c>b</c>, in cm (specs/036): the answer is <c>a · b : 2</c> cm².</summary>
    public const string TriangleArea = "triangle-area";

    /// <summary>The area of a parallelogram with base <c>a</c> and height <c>b</c>, in cm (specs/049): the answer is <c>a · b</c> cm².</summary>
    public const string ParallelogramArea = "parallelogram-area";

    /// <summary>The area of a trapezoid with parallel sides <c>a</c> and <c>b</c> and height <c>c</c>, in cm (specs/050): the answer is <c>(a + b) · c : 2</c> cm².</summary>
    public const string TrapezoidArea = "trapezoid-area";

    /// <summary>The circumference of a circle with a diameter, <c>b</c> = 1, or a radius, <c>b</c> = 2, of <c>a</c> cm (specs/076): the answer is 3.14 times the diameter, in cm.</summary>
    public const string CircleCircumference = "circle-circumference";

    /// <summary>The volume of a pyramid <c>c</c> high on a rectangle <c>a</c> long and <c>b</c> wide (specs/107).</summary>
    public const string PyramidVolume = "pyramid-volume";

    /// <summary>The area <c>a</c> in the unit <c>b</c>, written in the unit <c>c</c>, each unit given by its side in millimetres (specs/106).</summary>
    public const string AreaUnit = "area-unit";

    /// <summary>The x where the line <c>y = ax + b</c> crosses the x-axis (specs/104).</summary>
    public const string LineZero = "line-zero";

    /// <summary>A speed of <c>a</c> metres per second in kilometres per hour (<c>b</c> = 1), or of <c>a</c> kilometres per hour in metres per second (<c>b</c> = 2) (specs/103).</summary>
    public const string SpeedUnit = "speed-unit";

    /// <summary>The angles of a polygon with <c>a</c> sides: all together when <c>b</c> is 0, each of them when it is 1 and they are equal, or else the last, when the others make <c>b</c> degrees (specs/102).</summary>
    public const string PolygonAngles = "polygon-angles";

    /// <summary>How many of <c>c</c> draws can be expected to give red from a bag with <c>a</c> red and <c>b</c> blue balls (specs/101).</summary>
    public const string ExpectedCount = "expected-count";

    /// <summary><c>a · b</c> where both have two digits and are not whole tens (specs/100).</summary>
    public const string LongProduct = "long-product";

    /// <summary>Two similar triangles: the sides <c>a</c> and <c>b</c> of the first, and the side <c>c</c> of the second that matches <c>a</c> (specs/099).</summary>
    public const string SimilarTriangles = "similar-triangles";

    /// <summary><c>a : b</c> where <c>b</c> has one digit and the answer has two (specs/098).</summary>
    public const string TwoDigitQuotient = "two-digit-quotient";

    /// <summary>What is left over when <c>a</c> is divided by <c>b</c> (specs/097).</summary>
    public const string DivisionRemainder = "division-remainder";

    /// <summary><c>a · b</c> where <c>a</c> has two digits and is not whole tens, and <c>b</c> has one digit (specs/096).</summary>
    public const string TwoDigitProduct = "two-digit-product";

    /// <summary><c>a − b</c> where <c>b</c> has two digits and is not whole tens, and something is left (specs/095).</summary>
    public const string TwoDigitDifference = "two-digit-difference";

    /// <summary><c>a + b</c> with two-digit numbers, neither of them whole tens (specs/094).</summary>
    public const string TwoDigitSum = "two-digit-sum";

    /// <summary><c>a − b</c> with whole numbers up to 20 and something left (specs/093).</summary>
    public const string TakeAway = "take-away";

    /// <summary><c>x</c> when <c>a · x + y = c</c> and <c>b · x + y = d</c>; a <c>b</c> below 0 stands for <c>|b| · x − y = d</c> (specs/092).</summary>
    public const string EquationPair = "equation-pair";

    /// <summary>What <c>a</c> kr is after growing by <c>b</c> percent every year for <c>c</c> years; a <c>b</c> below 0 is a fall (specs/091).</summary>
    public const string RepeatedGrowth = "repeated-growth";

    /// <summary>The number to multiply by when something goes up (<c>b</c> = 1) or down (<c>b</c> = 2) by <c>a</c> percent (specs/090).</summary>
    public const string GrowthFactor = "growth-factor";

    /// <summary>The largest number that can be taken outside brackets in <c>a · x + b</c>; <c>b</c> is negative when it is subtracted (specs/089).</summary>
    public const string FactorOut = "factor-out";

    /// <summary>The number without <c>x</c> when <c>a(b · x + c)</c> is written without brackets; <c>c</c> is negative when it is subtracted (specs/088).</summary>
    public const string ExpandBrackets = "expand-brackets";

    /// <summary>The number before <c>x</c> when <c>a · x + b + c · x</c> is written with one term with <c>x</c>; <c>c</c> is negative when the last term is subtracted (specs/087).</summary>
    public const string LikeTerms = "like-terms";

    /// <summary>The number <c>a</c> tenths times 10 to the power of <c>b</c>, written out when <c>c</c> is 1; or its exponent when <c>c</c> is 2 (specs/086).</summary>
    public const string StandardForm = "standard-form";

    /// <summary>The exponent when <c>a</c> to the power of <c>b</c> is multiplied by <c>a</c> to the power of <c>c</c>, or divided by <c>a</c> to the power of <c>−c</c> when <c>c</c> is negative (specs/085).</summary>
    public const string PowerRule = "power-rule";

    /// <summary>In how many ways one of <c>a</c> things can go with one of <c>b</c>, and with one of <c>c</c> when that is not 1 (specs/084).</summary>
    public const string Combinations = "combinations";

    /// <summary>The interest on <c>a</c> kr at <c>b</c> percent a year for <c>c</c> months: whole years, with the interest taken out every year, or part of one year (specs/083).</summary>
    public const string SimpleInterest = "simple-interest";

    /// <summary>A length on a map or a drawing in the scale 1 : <c>b</c>. With <c>c</c> = 1, <c>a</c> is the length on paper in cm and the real one is asked for, in m below 1 : 1000 and in km from there; with <c>c</c> = 2, <c>a</c> is the real length in metres and the one on paper is asked for, in cm (specs/082).</summary>
    public const string MapScale = "map-scale";

    /// <summary>The speed in km/h of a car that drives <c>a</c> km in <c>b</c> half hours (specs/081).</summary>
    public const string TravelSpeed = "travel-speed";

    /// <summary>How many hours it takes to drive <c>a</c> km at <c>b</c> km/h, a whole number of hours or half an hour more (specs/080).</summary>
    public const string TravelTime = "travel-time";

    /// <summary>The volume of a cylinder <c>b</c> cm high, whose bottom is <c>a</c> cm across when <c>c</c> is 1, or has a radius of <c>a</c> cm when <c>c</c> is 2, with 3.14 for π (specs/079).</summary>
    public const string CylinderVolume = "cylinder-volume";

    /// <summary>The diameter, <c>b</c> = 1, or the radius, <c>b</c> = 2, of a circle whose circumference is <c>a</c> hundredths of a centimetre: the answer is the circumference divided by 3.14, or half of that, in cm (specs/078).</summary>
    public const string CircleDiameter = "circle-diameter";

    /// <summary>The area of a circle with a diameter, <c>b</c> = 1, or a radius, <c>b</c> = 2, of <c>a</c> cm: the answer is 3.14 times the radius times the radius, in cm² (specs/077).</summary>
    public const string CircleArea = "circle-area";

    /// <summary>The value of <c>a · x + b</c> when <c>x = c</c> (specs/051): the answer is <c>a · c + b</c>.</summary>
    public const string Substitution = "substitution";

    /// <summary><c>a</c> things cost <c>b</c> kr; what do <c>c</c> of them cost (specs/037)? The answer is <c>c · (b : a)</c> kr.</summary>
    public const string UnitRate = "unit-rate";

    /// <summary>Ada and Ben share <c>c</c> kr in the ratio <c>a : b</c>; what does Ada get (specs/038)? The answer is <c>a · c : (a + b)</c> kr.</summary>
    public const string RatioShare = "ratio-share";

    /// <summary>A price of <c>a</c> kr cut by <c>b</c> %; what is the new price (specs/039)? The answer is <c>a − a · b : 100</c> kr.</summary>
    public const string Discount = "discount";

    /// <summary>A price of <c>a</c> kr raised by <c>b</c> %; what is the new price (specs/044)? The answer is <c>a + a · b : 100</c> kr.</summary>
    public const string Markup = "markup";

    /// <summary>A car drives at <c>a</c> km/h for <c>b</c> hours; how far does it go (specs/052)? The answer is <c>a · b</c> km.</summary>
    public const string Distance = "distance";

    /// <summary>A line goes through (<c>a</c>, <c>b</c>) and (<c>c</c>, <c>d</c>); what is its slope (specs/053)? The answer is <c>(d − b) / (c − a)</c>.</summary>
    public const string Slope = "slope";

    /// <summary>A line goes through (<c>a</c>, <c>b</c>) and (<c>c</c>, <c>d</c>); where does it cross the y axis (specs/055)? The answer is <c>b − a · (d − b) / (c − a)</c>.</summary>
    public const string Intercept = "intercept";

    /// <summary>What is the range of <c>a</c>, <c>b</c>, <c>c</c>, and <c>d</c> (specs/054)? The answer is the largest less the smallest.</summary>
    public const string DataRange = "range";

    /// <summary>A sequence starts <c>a</c>, <c>b</c>, <c>c</c> and changes by the same amount each time; what is term number <c>d</c> (specs/058)? The answer is <c>a + (d − 1) · (b − a)</c>.</summary>
    public const string NumberSequence = "sequence";

    /// <summary>What is the median of <c>a</c>, <c>b</c>, <c>c</c>, and <c>d</c> (specs/056)? The answer is midway between the two in the middle when they stand in order.</summary>
    public const string Median = "median";

    /// <summary>Of <c>b</c> pupils, <c>a</c> cycle; what percentage cycle (specs/045)? The answer is <c>a · 100 : b</c> %.</summary>
    public const string FindPercent = "find-percent";

    /// <summary>A bag holds <c>a</c> red and <c>b</c> blue balls; how probable is it that one drawn is red (specs/057)? The answer is <c>a/(a + b)</c>.</summary>
    public const string Probability = "probability";

    /// <summary><c>a/b · c/d</c>, two proper fractions (specs/059).</summary>
    public const string FractionProduct = "fraction-product";

    /// <summary><c>a/b : c/d</c>, two proper fractions (specs/060).</summary>
    public const string FractionQuotient = "fraction-quotient";

    /// <summary><c>a + b</c>, two decimals given as whole numbers of hundredths (specs/061).</summary>
    public const string DecimalSum = "decimal-sum";

    /// <summary><c>a − b</c>, two decimals given as whole numbers of hundredths (specs/062).</summary>
    public const string DecimalDifference = "decimal-difference";

    /// <summary><c>a · b</c>, a number with tenths times a whole number or one with tenths, both given as whole numbers of hundredths (specs/063).</summary>
    public const string DecimalProduct = "decimal-product";

    /// <summary><c>a · b</c> for a decimal and 10 or 100, both given as whole numbers of hundredths (specs/067).</summary>
    public const string DecimalShift = "decimal-shift";

    /// <summary><c>a</c> rounded to the nearest <c>b</c>, a tenth or a whole number, both given as whole numbers of hundredths (specs/069).</summary>
    public const string DecimalRound = "decimal-round";

    /// <summary><c>a : b</c> for a number and 10 or 100, both given as whole numbers of hundredths (specs/068).</summary>
    public const string PlaceQuotient = "place-quotient";

    /// <summary><c>a : b</c>, a number with tenths by a whole number, or a number by one with tenths, both given as whole numbers of hundredths (specs/064).</summary>
    public const string DecimalQuotient = "decimal-quotient";

    /// <summary><c>a/b</c> as a decimal (specs/065).</summary>
    public const string FractionDecimal = "fraction-decimal";

    /// <summary>A decimal as a fraction, <c>a</c> tenths or hundredths (specs/066).</summary>
    public const string DecimalFraction = "decimal-fraction";

    /// <summary>A mixed number, <c>a</c> wholes and <c>b/c</c>, as one fraction (specs/070).</summary>
    public const string MixedFraction = "mixed-fraction";

    /// <summary><c>a/b</c>, above 1, as a mixed number (specs/071).</summary>
    public const string FractionMixed = "fraction-mixed";

    /// <summary><c>a/b</c>, below 1, in lowest terms (specs/072).</summary>
    public const string SimplifyFraction = "simplify-fraction";

    /// <summary><c>a · b/c</c>, a whole number times a fraction (specs/073).</summary>
    public const string FractionTimes = "fraction-times";

    /// <summary><c>a/b : c</c>, a fraction divided by a whole number (specs/074).</summary>
    public const string FractionShare = "fraction-share";

    /// <summary><c>a : b/c</c>, a whole number divided by a fraction (specs/075).</summary>
    public const string WholeByFraction = "whole-by-fraction";

    /// <summary><c>b</c> % of the pupils cycle, which is <c>a</c> pupils; how many pupils are there in all (specs/046)? The answer is <c>a · 100 : b</c>.</summary>
    public const string PercentWhole = "percent-whole";

    /// <summary>A price was <c>a</c> kr and is now <c>b</c> kr; how many percent is it cut by (specs/047)? The answer is <c>(a − b) · 100 : a</c>.</summary>
    public const string CutPercent = "cut-percent";

    /// <summary>A price was <c>a</c> kr and is now <c>b</c> kr; how many percent is it raised by (specs/048)? The answer is <c>(b − a) · 100 : a</c>.</summary>
    public const string RisePercent = "rise-percent";

    /// <summary>A rectangle with a perimeter of <c>a</c> cm and one side of <c>b</c> cm; how long is the other side (specs/040)? The answer is <c>a : 2 − b</c> cm.</summary>
    public const string PerimeterSide = "perimeter-side";

    /// <summary>A rectangle with an area of <c>a</c> cm² and one side of <c>b</c> cm; how long is the other side (specs/041)? The answer is <c>a : b</c> cm.</summary>
    public const string AreaSide = "area-side";

    /// <summary>A box with a volume of <c>a</c> cm³ and a bottom <c>b</c> cm by <c>c</c> cm; how high is it (specs/042)? The answer is <c>a : (b · c)</c> cm.</summary>
    public const string BoxHeight = "box-height";

    /// <summary>Three numbers have the mean <c>a</c>, and two of them are <c>b</c> and <c>c</c>; what is the third (specs/043)? The answer is <c>3 · a − b − c</c>.</summary>
    public const string MeanMissing = "mean-missing";

    /// <summary><c>a/b − c/d</c> with <c>b ≠ d</c>: the answer is the difference, above 0 (specs/022).</summary>
    public const string UnlikeFractionDifference = "unlike-fraction-difference";

    /// <summary>Whether the form adds or subtracts fractions with different denominators, which has a third and a fourth number (specs/022).</summary>
    public static bool IsUnlike(string form) => form is UnlikeFractionSum or UnlikeFractionDifference;

    /// <summary>Whether the form asks about an L-shape, which has a third and a fourth number (specs/018).</summary>
    public static bool IsLShape(string form) => form is LArea or LPerimeter;

    /// <summary>
    /// The third number of a fixed prompt: <c>c</c> for the forms that have one, and none for another form,
    /// whatever the prompt carries, so a stray <c>c</c> never turns a question into one the help cannot explain (PR 65
    /// review).
    /// </summary>
    public static int? ThirdNumber(string form, IReadOnlyDictionary<string, int> prompt) =>
        form is TwoStep or SignedEquation or PlusTimes or MinusTimes or BracketsTimes or BothSides or EqualFraction or FractionSum or FractionDifference or FractionOf or LArea or LPerimeter or UnlikeFractionSum or UnlikeFractionDifference or PlaceValue or LengthUnit or TimeUnit or VolumeUnit or MassUnit or MissingAngle or Mean or CuboidVolume or CuboidSurface or UnitRate or RatioShare or BoxHeight or MeanMissing or TrapezoidArea or Substitution or Slope or Intercept or DataRange or NumberSequence or Median or FractionProduct or FractionQuotient or MixedFraction or FractionTimes or FractionShare or WholeByFraction or CylinderVolume or MapScale or SimpleInterest or RepeatedGrowth or AreaUnit or PyramidVolume or ExpectedCount or SimilarTriangles or Combinations or PowerRule or StandardForm or LikeTerms or ExpandBrackets or EquationPair && prompt.TryGetValue("c", out var c) ? c : null;

    /// <summary>The fourth number of a fixed prompt: <c>d</c> for a both-sides equation (specs/012 FR-001), an L-shape (specs/018), fractions with different denominators (specs/022), two fractions to multiply (specs/059) or divide (specs/060), the second point of a line (specs/053, specs/055), and the last two numbers of a range (specs/054), and the third term of a sequence and the number of the term asked for (specs/058), and the last two numbers of a median (specs/056), and what the second of two equations comes to (specs/092) only, as for <see cref="ThirdNumber"/>.</summary>
    public static int? FourthNumber(string form, IReadOnlyDictionary<string, int> prompt) =>
        form is BothSides or LArea or LPerimeter or UnlikeFractionSum or UnlikeFractionDifference or Slope or Intercept or DataRange or NumberSequence or Median or FractionProduct or FractionQuotient or EquationPair && prompt.TryGetValue("d", out var d) ? d : null;
}

/// <summary>A registered, versioned answer validator. The implementation must match its registry entry.</summary>
public interface IAnswerValidator
{
    NamedVersion Identity { get; }

    /// <summary>The question form this validator judges; the learner app draws the prompt by it.</summary>
    string Form { get; }

    /// <summary>The answer this validator accepts for the instance; served only to the check summary (specs/006 research R5).</summary>
    int ExpectedAnswer(Instance instance);

    /// <summary>The kind of answer this validator reads: a whole number unless it says otherwise (specs/016 FR-002).</summary>
    string AnswerKind => ResponseArtifact.Integer;

    /// <summary>For a fraction, the denominator under <see cref="ExpectedAnswer"/>, and for a decimal the power of ten (specs/061); null for a whole number (specs/016).</summary>
    int? ExpectedDenominator(Instance instance) => null;

    /// <summary>For a mixed number, the whole number before the fraction (specs/071); null for every other kind.</summary>
    int? ExpectedWholes(Instance instance) => null;

    /// <summary>Reads what the learner wrote as this validator's kind of answer.</summary>
    ResponseArtifact Read(string? text) => ResponseArtifact.ReadInteger(text);

    ValidationResult Validate(Instance instance, ResponseArtifact artifact);
}

/// <summary>Validators by <c>name@version</c>; definitions pin the one they use.</summary>
public sealed class ValidatorRegistry
{
    private readonly Dictionary<string, IAnswerValidator> _validators = new(StringComparer.Ordinal);

    public static ValidatorRegistry Default()
    {
        var registry = new ValidatorRegistry();
        registry.Register(new IntegerAnswerValidator());
        registry.Register(new EquationAnswerValidator());
        registry.Register(new FactorAnswerValidator());
        registry.Register(new TwoStepAnswerValidator());
        registry.Register(new BothSidesAnswerValidator());
        registry.Register(new MissingPartAnswerValidator());
        registry.Register(IntegerPairAnswerValidator.Sum());
        registry.Register(IntegerPairAnswerValidator.Difference());
        registry.Register(FractionAnswerValidator.Part());
        registry.Register(FractionAnswerValidator.Point());
        registry.Register(new EqualFractionAnswerValidator());
        registry.Register(FractionAnswerValidator.Sum());
        registry.Register(FractionAnswerValidator.Difference());
        registry.Register(FractionAnswerValidator.UnlikeSum());
        registry.Register(FractionAnswerValidator.UnlikeDifference());
        registry.Register(ShareAnswerValidator.FractionOf());
        registry.Register(ShareAnswerValidator.HundredGrid());
        registry.Register(ShareAnswerValidator.FractionPercent());
        registry.Register(ShareAnswerValidator.PercentOf());
        registry.Register(ShapeAnswerValidator.GridPerimeter());
        registry.Register(ShapeAnswerValidator.SidePerimeter());
        registry.Register(ShapeAnswerValidator.GridArea());
        registry.Register(ShapeAnswerValidator.SideArea());
        registry.Register(ShapeAnswerValidator.LArea());
        registry.Register(ShapeAnswerValidator.LPerimeter());
        registry.Register(PowerAnswerValidator.SquareNumber());
        registry.Register(PowerAnswerValidator.Power());
        registry.Register(PowerAnswerValidator.SquareRoot());
        registry.Register(PowerAnswerValidator.Hypotenuse());
        registry.Register(PowerAnswerValidator.Leg());
        registry.Register(MultiplicationAnswerValidator.GroupsOf());
        registry.Register(MultiplicationAnswerValidator.Times());
        registry.Register(MultiplicationAnswerValidator.Quotient());
        registry.Register(SignedAnswerValidator.Product());
        registry.Register(SignedAnswerValidator.Quotient());
        registry.Register(SignedAnswerValidator.Equation());
        registry.Register(SignedAnswerValidator.Order(QuestionForms.PlusTimes));
        registry.Register(SignedAnswerValidator.Order(QuestionForms.MinusTimes));
        registry.Register(SignedAnswerValidator.Order(QuestionForms.BracketsTimes));
        registry.Register(SignedAnswerValidator.Common(QuestionForms.CommonFactor));
        registry.Register(SignedAnswerValidator.Common(QuestionForms.CommonMultiple));
        registry.Register(SignedAnswerValidator.Round());
        registry.Register(SignedAnswerValidator.PlaceValue());
        registry.Register(SignedAnswerValidator.LengthUnit());
        registry.Register(SignedAnswerValidator.TimeUnit());
        registry.Register(SignedAnswerValidator.VolumeUnit());
        registry.Register(SignedAnswerValidator.MassUnit());
        registry.Register(SignedAnswerValidator.MissingAngle());
        registry.Register(SignedAnswerValidator.Mean());
        registry.Register(SignedAnswerValidator.CuboidVolume());
        registry.Register(SignedAnswerValidator.CuboidSurface());
        registry.Register(SignedAnswerValidator.TriangleArea());
        registry.Register(SignedAnswerValidator.ParallelogramArea());
        registry.Register(SignedAnswerValidator.TrapezoidArea());
        registry.Register(DecimalAnswerValidator.Circumference());
        registry.Register(SignedAnswerValidator.PyramidVolume());
        registry.Register(SignedAnswerValidator.AreaUnit());
        registry.Register(SignedAnswerValidator.LineZero());
        registry.Register(DecimalAnswerValidator.SpeedUnit());
        registry.Register(SignedAnswerValidator.PolygonAngles());
        registry.Register(SignedAnswerValidator.ExpectedCount());
        registry.Register(SignedAnswerValidator.LongProduct());
        registry.Register(SignedAnswerValidator.SimilarTriangles());
        registry.Register(SignedAnswerValidator.TwoDigitQuotient());
        registry.Register(SignedAnswerValidator.DivisionRemainder());
        registry.Register(SignedAnswerValidator.TwoDigitProduct());
        registry.Register(SignedAnswerValidator.TwoDigitDifference());
        registry.Register(SignedAnswerValidator.TwoDigitSum());
        registry.Register(SignedAnswerValidator.TakeAway());
        registry.Register(SignedAnswerValidator.EquationPair());
        registry.Register(DecimalAnswerValidator.RepeatedGrowth());
        registry.Register(DecimalAnswerValidator.GrowthFactor());
        registry.Register(SignedAnswerValidator.FactorOut());
        registry.Register(SignedAnswerValidator.ExpandBrackets());
        registry.Register(SignedAnswerValidator.LikeTerms());
        registry.Register(SignedAnswerValidator.StandardForm());
        registry.Register(SignedAnswerValidator.PowerRule());
        registry.Register(SignedAnswerValidator.Combinations());
        registry.Register(DecimalAnswerValidator.SimpleInterest());
        registry.Register(DecimalAnswerValidator.MapScale());
        registry.Register(DecimalAnswerValidator.TravelSpeed());
        registry.Register(DecimalAnswerValidator.TravelTime());
        registry.Register(DecimalAnswerValidator.CylinderVolume());
        registry.Register(DecimalAnswerValidator.CircleMeasure());
        registry.Register(DecimalAnswerValidator.CircleArea());
        registry.Register(SignedAnswerValidator.Substitution());
        registry.Register(SignedAnswerValidator.UnitRate());
        registry.Register(SignedAnswerValidator.RatioShare());
        registry.Register(SignedAnswerValidator.Discount());
        registry.Register(SignedAnswerValidator.Markup());
        registry.Register(SignedAnswerValidator.Distance());
        registry.Register(SignedAnswerValidator.Slope());
        registry.Register(SignedAnswerValidator.Intercept());
        registry.Register(SignedAnswerValidator.DataRange());
        registry.Register(SignedAnswerValidator.NumberSequence());
        registry.Register(SignedAnswerValidator.Median());
        registry.Register(SignedAnswerValidator.FindPercent());
        registry.Register(FractionAnswerValidator.Probability());
        registry.Register(FractionAnswerValidator.Product());
        registry.Register(FractionAnswerValidator.Quotient());
        registry.Register(DecimalAnswerValidator.Sum());
        registry.Register(DecimalAnswerValidator.Difference());
        registry.Register(DecimalAnswerValidator.Product());
        registry.Register(DecimalAnswerValidator.Quotient());
        registry.Register(DecimalAnswerValidator.Shift());
        registry.Register(DecimalAnswerValidator.PlaceQuotient());
        registry.Register(DecimalAnswerValidator.Round());
        registry.Register(DecimalAnswerValidator.Fraction());
        registry.Register(FractionAnswerValidator.Decimal());
        registry.Register(FractionAnswerValidator.Mixed());
        registry.Register(new MixedAnswerValidator());
        registry.Register(FractionAnswerValidator.Simplify());
        registry.Register(FractionAnswerValidator.Times());
        registry.Register(FractionAnswerValidator.Share());
        registry.Register(FractionAnswerValidator.WholeByFraction());
        registry.Register(SignedAnswerValidator.PercentWhole());
        registry.Register(SignedAnswerValidator.CutPercent());
        registry.Register(SignedAnswerValidator.RisePercent());
        registry.Register(SignedAnswerValidator.PerimeterSide());
        registry.Register(SignedAnswerValidator.AreaSide());
        registry.Register(SignedAnswerValidator.BoxHeight());
        registry.Register(SignedAnswerValidator.MeanMissing());
        return registry;
    }

    public void Register(IAnswerValidator validator)
    {
        _validators[validator.Identity.Key] = validator;
    }

    public bool TryGet(NamedVersion identity, out IAnswerValidator validator) => _validators.TryGetValue(identity.Key, out validator!);

    /// <summary>The validator a definition pins; throws when content names one that is not implemented.</summary>
    public IAnswerValidator Get(NamedVersion identity) =>
        TryGet(identity, out var validator) ? validator : throw new UnknownValidatorException(identity.Key);

    public IReadOnlyCollection<string> Keys => _validators.Keys;
}

public sealed class UnknownValidatorException(string key) : Exception($"Validator {key} is registered in content but not implemented.")
{
    public string Key { get; } = key;
}
