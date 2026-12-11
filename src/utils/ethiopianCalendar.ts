import holidaysJson from '../../nigat-wpf/Assets/holidays.json';

export type EthiopianTimeMode = 'EthiopianTime' | 'Standard24h' | 'Standard12h';
export type AppLanguage = 'en' | 'am';

export interface EthiopianDate {
  year: number;
  month: number;
  day: number;
  dayOfWeek: number; // 0 = Sunday .. 6 = Saturday
}

export interface HolidayOccurrence {
  id: string;
  nameEn: string;
  nameAm: string;
  gregorianDate: Date;
  ethiopianDate: EthiopianDate;
  isFasting: boolean;
  verified: boolean;
}

const ETHIOPIC_EPOCH_JDN = 1724221;

export const AMHARIC_MONTHS = [
  'መስከረም',
  'ጥቅምት',
  'ኅዳር',
  'ታኅሣሥ',
  'ጥር',
  'የካቲት',
  'መጋቢት',
  'ሚያዝያ',
  'ግንቦት',
  'ሰኔ',
  'ሐምሌ',
  'ነሐሴ',
  'ጳጉሜን',
];

export const ENGLISH_MONTHS = [
  'Meskerem',
  'Tikimt',
  'Hidar',
  'Tahsas',
  'Tir',
  'Yekatit',
  'Megabit',
  'Miazia',
  'Ginbot',
  'Sene',
  'Hamle',
  'Nehase',
  'Pagumen',
];

export const AMHARIC_WEEKDAYS = ['እሑድ', 'ሰኞ', 'ማክሰኞ', 'ረቡዕ', 'ሐሙስ', 'ዓርብ', 'ቅዳሜ'];
export const ENGLISH_WEEKDAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

export function isEthiopianLeapYear(ethYear: number): boolean {
  return (ethYear + 1) % 4 === 0;
}

export function getDaysInEthiopianMonth(ethYear: number, ethMonth: number): number {
  if (ethMonth < 1 || ethMonth > 13) {
    throw new RangeError('Ethiopian month must be between 1 and 13.');
  }
  return ethMonth <= 12 ? 30 : isEthiopianLeapYear(ethYear) ? 6 : 5;
}

export function gregorianToJdn(year: number, month: number, day: number): number {
  const a = Math.floor((14 - month) / 12);
  const y = year + 4800 - a;
  const m = month + 12 * a - 3;
  return (
    day +
    Math.floor((153 * m + 2) / 5) +
    365 * y +
    Math.floor(y / 4) -
    Math.floor(y / 100) +
    Math.floor(y / 400) -
    32045
  );
}

export function jdnToGregorian(jdn: number): Date {
  let l = jdn + 68569;
  const n = Math.floor((4 * l) / 146097);
  l -= Math.floor((146097 * n + 3) / 4);
  const i = Math.floor((4000 * (l + 1)) / 1461001);
  l = l - Math.floor((1461 * i) / 4) + 31;
  const j = Math.floor((80 * l) / 2447);
  const day = l - Math.floor((2447 * j) / 80);
  l = Math.floor(j / 11);
  const month = j + 2 - 12 * l;
  const year = 100 * (n - 49) + i + l;
  return new Date(year, month - 1, day);
}

export function ethiopianToJdn(year: number, month: number, day: number): number {
  const maxDay = getDaysInEthiopianMonth(year, month);
  if (day < 1 || day > maxDay) {
    throw new RangeError(`Invalid Ethiopian day ${day} for ${month}/${year}`);
  }
  return ETHIOPIC_EPOCH_JDN + 365 * (year - 1) + Math.floor(year / 4) + 30 * (month - 1) + (day - 1);
}

export function jdnToEthiopian(jdn: number): EthiopianDate {
  const daysSinceEpoch = jdn - ETHIOPIC_EPOCH_JDN;
  const cycles = Math.floor(daysSinceEpoch / 1461);
  const remainder = daysSinceEpoch % 1461;

  let yearInCycle: number;
  let dayInYear: number;

  if (remainder < 365) {
    yearInCycle = 0;
    dayInYear = remainder;
  } else if (remainder < 730) {
    yearInCycle = 1;
    dayInYear = remainder - 365;
  } else if (remainder < 1096) {
    yearInCycle = 2;
    dayInYear = remainder - 730;
  } else {
    yearInCycle = 3;
    dayInYear = remainder - 1096;
  }

  return {
    year: 4 * cycles + yearInCycle + 1,
    month: Math.floor(dayInYear / 30) + 1,
    day: (dayInYear % 30) + 1,
    dayOfWeek: (jdn + 1) % 7,
  };
}

export function toEthiopian(date: Date): EthiopianDate {
  const jdn = gregorianToJdn(date.getFullYear(), date.getMonth() + 1, date.getDate());
  return jdnToEthiopian(jdn);
}

export function toGregorian(ethYear: number, ethMonth: number, ethDay: number): Date {
  return jdnToGregorian(ethiopianToJdn(ethYear, ethMonth, ethDay));
}

export function formatEthiopianDate(eth: EthiopianDate, lang: AppLanguage): string {
  const weekday = lang === 'am' ? AMHARIC_WEEKDAYS[eth.dayOfWeek] : ENGLISH_WEEKDAYS[eth.dayOfWeek];
  const month = lang === 'am' ? AMHARIC_MONTHS[eth.month - 1] : ENGLISH_MONTHS[eth.month - 1];
  const era = lang === 'am' ? 'ዓ.ም' : 'E.C.';
  const sep = lang === 'am' ? '፣ ' : ', ';
  return `${weekday}${sep}${month} ${eth.day} ${eth.year} ${era}`;
}

export function formatTime(date: Date, mode: EthiopianTimeMode, lang: AppLanguage): string {
  const hours = date.getHours();
  const minutes = String(date.getMinutes()).padStart(2, '0');

  if (mode === 'Standard24h') {
    return `${String(hours).padStart(2, '0')}:${minutes}`;
  }
  if (mode === 'Standard12h') {
    const h12 = hours % 12 === 0 ? 12 : hours % 12;
    const ampm = hours >= 12 ? 'PM' : 'AM';
    return `${h12}:${minutes} ${ampm}`;
  }

  const shifted = (hours - 6 + 24) % 12;
  const ethHour = shifted === 0 ? 12 : shifted;
  let period: string;
  if (hours >= 6 && hours < 12) period = lang === 'am' ? 'ጠዋት' : 'Morning';
  else if (hours >= 12 && hours < 18) period = lang === 'am' ? 'ከሰዓት' : 'Afternoon';
  else if (hours >= 18 && hours < 22) period = lang === 'am' ? 'ማታ' : 'Evening';
  else period = lang === 'am' ? 'ሌሊት' : 'Night';

  return `${ethHour}:${minutes} ${period}`;
}

export function getUpcomingHoliday(localToday: Date): HolidayOccurrence | null {
  const today = new Date(localToday.getFullYear(), localToday.getMonth(), localToday.getDate());
  const ethToday = toEthiopian(today);
  const candidates: HolidayOccurrence[] = [];

  for (const h of holidaysJson.fixedEthiopianHolidays) {
    for (const offset of [0, 1]) {
      const targetYear = ethToday.year + offset;
      const day =
        'postLeapEthDay' in h && typeof h.postLeapEthDay === 'number' && isEthiopianLeapYear(targetYear - 1)
          ? h.postLeapEthDay
          : h.ethDay;
      const greg = toGregorian(targetYear, h.ethMonth, day);
      if (greg >= today) {
        candidates.push({
          id: h.id,
          nameEn: h.nameEn,
          nameAm: h.nameAm,
          gregorianDate: greg,
          ethiopianDate: toEthiopian(greg),
          isFasting: h.isFasting,
          verified: h.verified,
        });
        break;
      }
    }
  }

  for (const h of holidaysJson.fixedGregorianHolidays) {
    for (const offset of [0, 1]) {
      const greg = new Date(today.getFullYear() + offset, h.gregMonth - 1, h.gregDay);
      if (greg >= today) {
        candidates.push({
          id: h.id,
          nameEn: h.nameEn,
          nameAm: h.nameAm,
          gregorianDate: greg,
          ethiopianDate: toEthiopian(greg),
          isFasting: h.isFasting,
          verified: h.verified,
        });
        break;
      }
    }
  }

  for (const h of holidaysJson.moveableHolidays) {
    const [y, m, d] = h.gregDate.split('-').map(Number);
    const greg = new Date(y, m - 1, d);
    if (greg >= today) {
      candidates.push({
        id: h.id,
        nameEn: h.nameEn,
        nameAm: h.nameAm,
        gregorianDate: greg,
        ethiopianDate: toEthiopian(greg),
        isFasting: h.isFasting,
        verified: h.verified,
      });
    }
  }

  candidates.sort((a, b) => a.gregorianDate.getTime() - b.gregorianDate.getTime());
  return candidates[0] ?? null;
}

export interface CalendarVerificationResult {
  daysRoundTripped: number;
  newYearsVerified: number;
  pagumeCasesVerified: number;
  passed: boolean;
}

export function runCalendarSelfVerification(): CalendarVerificationResult {
  const expectedNewYears: Array<[number, number, number, number]> = [
    [2014, 2021, 9, 11],
    [2015, 2022, 9, 11],
    [2016, 2023, 9, 12],
    [2017, 2024, 9, 11],
    [2018, 2025, 9, 11],
    [2019, 2026, 9, 11],
    [2020, 2027, 9, 12],
    [2021, 2028, 9, 11],
  ];

  for (const [ey, gy, gm, gd] of expectedNewYears) {
    const g = toGregorian(ey, 1, 1);
    if (g.getFullYear() !== gy || g.getMonth() + 1 !== gm || g.getDate() !== gd) {
      return { daysRoundTripped: 0, newYearsVerified: 0, pagumeCasesVerified: 0, passed: false };
    }
  }

  const pagume6 = toGregorian(2015, 13, 6);
  const pagume5 = toGregorian(2016, 13, 5);
  if (
    pagume6.getFullYear() !== 2023 ||
    pagume6.getMonth() + 1 !== 9 ||
    pagume6.getDate() !== 11 ||
    pagume5.getFullYear() !== 2024 ||
    pagume5.getMonth() + 1 !== 9 ||
    pagume5.getDate() !== 10
  ) {
    return { daysRoundTripped: 0, newYearsVerified: expectedNewYears.length, pagumeCasesVerified: 0, passed: false };
  }

  let count = 0;
  const cursor = new Date(2005, 0, 1);
  const end = new Date(2030, 11, 31);
  while (cursor <= end) {
    const eth = toEthiopian(cursor);
    const back = toGregorian(eth.year, eth.month, eth.day);
    if (
      back.getFullYear() !== cursor.getFullYear() ||
      back.getMonth() !== cursor.getMonth() ||
      back.getDate() !== cursor.getDate() ||
      eth.dayOfWeek !== cursor.getDay()
    ) {
      return {
        daysRoundTripped: count,
        newYearsVerified: expectedNewYears.length,
        pagumeCasesVerified: 2,
        passed: false,
      };
    }
    count++;
    cursor.setDate(cursor.getDate() + 1);
  }

  return {
    daysRoundTripped: count,
    newYearsVerified: expectedNewYears.length,
    pagumeCasesVerified: 2,
    passed: true,
  };
}
