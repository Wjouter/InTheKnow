import { describe, expect, it } from 'vitest';
import { detect, type Browser, type Device } from './device';

// 019 research R11. The first column is what the browser says about itself, as real browsers do.
const iphone = (os: string, rest = 'Version/18.0 Mobile/15E148 Safari/604.1') =>
	`Mozilla/5.0 (iPhone; CPU iPhone OS ${os} like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) ${rest}`;
const mac = (version: string) => `Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/${version} Safari/605.1.15`;
const android = (rest: string, device = 'K') => `Mozilla/5.0 (Linux; Android 10; ${device}) AppleWebKit/537.36 (KHTML, like Gecko) ${rest}`;
const linux = 'Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36';
const windows = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36';

const phone = { touchPoints: 5, coarse: true };
const mouse = { touchPoints: 0, coarse: false };
const app = { standalone: true };
const lacks = { push: false };

const cases: [name: string, userAgent: string, browser: Partial<Browser>, expected: [Device['kind'], Device['app'], Device['push']]][] = [
	['iPhone, Safari', iphone('18_6'), { ...phone, ...lacks }, ['apple', 'possible', 'homeScreen']],
	['iPhone, exactly 16.4', iphone('16_4'), { ...phone, ...lacks }, ['apple', 'possible', 'homeScreen']],
	['iPhone, 16.3', iphone('16_3'), { ...phone, ...lacks }, ['apple', 'iosTooOld', 'iosTooOld']],
	['iPhone, 15', iphone('15_8_1'), { ...phone, ...lacks }, ['apple', 'iosTooOld', 'iosTooOld']],
	['iPhone, Chrome', iphone('18_6', 'CriOS/143.0.0.0 Mobile/15E148 Safari/604.1'), { ...phone, ...lacks }, ['apple', 'possible', 'homeScreen']],
	['iPhone, from the Home Screen', iphone('18_6', 'Mobile/15E148'), { ...phone, ...app }, ['apple', 'installed', 'ask']],
	['iPhone 15, from the Home Screen', iphone('15_8', 'Mobile/15E148'), { ...phone, ...app, ...lacks }, ['apple', 'installed', 'iosTooOld']],
	['iPhone, inside another app', iphone('18_6', 'Mobile/15E148'), { ...phone, ...lacks }, ['apple', 'insideApp', 'insideApp']],
	['iPhone, inside Instagram', iphone('18_6', 'Mobile/15E148 Instagram 400.0.0 Safari/604.1'), { ...phone, ...lacks }, ['apple', 'insideApp', 'insideApp']],
	['iPad, which says it is a Mac', mac('18.6'), { ...phone, ...lacks }, ['apple', 'possible', 'homeScreen']],
	['iPad, 16.3', mac('16.3'), { ...phone, ...lacks }, ['apple', 'iosTooOld', 'iosTooOld']],
	['Android, Chrome', android('Chrome/143.0.0.0 Mobile Safari/537.36'), phone, ['android', 'possible', 'ask']],
	['Android, Samsung Internet', android('SamsungBrowser/29.0 Chrome/136.0.0.0 Mobile Safari/537.36'), phone, ['android', 'possible', 'ask']],
	['Android, Firefox', 'Mozilla/5.0 (Android 15; Mobile; rv:146.0) Gecko/146.0 Firefox/146.0', phone, ['android', 'possible', 'ask']],
	['Android, from the Home Screen', android('Chrome/143.0.0.0 Mobile Safari/537.36'), { ...phone, ...app }, ['android', 'installed', 'ask']],
	['Android, a browser without the functions', android('Chrome/80.0.0.0 Mobile Safari/537.36'), { ...phone, ...lacks }, ['android', 'possible', 'browser']],
	['Android, inside another app', android('Version/4.0 Chrome/143.0.0.0 Mobile Safari/537.36', 'SM-S921B; wv'), { ...phone, ...lacks }, ['android', 'insideApp', 'insideApp']],
	['Android tablet, which says it is a computer', linux, phone, ['android', 'possible', 'ask']],
	['an unknown phone', 'Mozilla/5.0 (Mobile; Something 1.0)', phone, ['android', 'possible', 'ask']],
	['Linux laptop with a touch screen', linux, { touchPoints: 10, coarse: false }, ['computer', 'possible', 'ask']],
	['Windows', windows, mouse, ['computer', 'possible', 'ask']],
	['Mac', mac('18.6'), mouse, ['computer', 'possible', 'ask']],
	['a computer without the functions', windows, { ...mouse, ...lacks }, ['computer', 'possible', 'browser']]
];

describe('detect', () => {
	it.each(cases)('%s', (_, userAgent, browser, [kind, app, push]) => {
		expect(detect({ touchPoints: 0, coarse: false, standalone: false, push: true, ...browser, userAgent })).toEqual({ kind, app, push });
	});
});
