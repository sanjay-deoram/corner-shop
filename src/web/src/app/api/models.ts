// Friendly names for the generated types. schema.d.ts is written by `npm run contract:update`: never edit it.
import type { components } from './schema';

type Schemas = components['schemas'];

export type Product = Schemas['ProductResponse'];
export type ProductPage = Schemas['ProductPage'];
export type CartItem = Schemas['CartItem'];
export type Price = Schemas['PriceBreakdown'];
export type CouponStatus = Schemas['CouponStatus'];
export type CheckoutRequest = Schemas['CheckoutRequest'];
export type Order = Schemas['OrderResponse'];
export type CurrentUser = Schemas['CurrentUser'];
