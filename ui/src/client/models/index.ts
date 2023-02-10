import * as coreClient from "@azure/core-client";

export interface RunbookDto {
  id: number;
  name: string;
  docId: number;
}

export interface RunbookCreateDto {
  name: string;
}

/** Optional parameters. */
export interface RunbookListOptionalParams
  extends coreClient.OperationOptions {}

/** Contains response data for the runbookList operation. */
export type RunbookListResponse = RunbookDto[];

/** Optional parameters. */
export interface RunbookCreateOptionalParams
  extends coreClient.OperationOptions {
  body?: RunbookCreateDto;
}

/** Contains response data for the runbookCreate operation. */
export type RunbookCreateResponse = RunbookDto;

/** Optional parameters. */
export interface RunbookGetOptionalParams extends coreClient.OperationOptions {}

/** Contains response data for the runbookGet operation. */
export type RunbookGetResponse = RunbookDto;

/** Optional parameters. */
export interface RunbookUpdateOptionalParams
  extends coreClient.OperationOptions {
  body?: RunbookDto;
}

/** Optional parameters. */
export interface RunbookDeleteOptionalParams
  extends coreClient.OperationOptions {}

/** Optional parameters. */
export interface StepwiseOptionalParams
  extends coreClient.ServiceClientOptions {
  /** Overrides client endpoint. */
  endpoint?: string;
}
