import * as coreClient from "@azure/core-client";

export interface Runbook {
  runbookId?: number;
  name?: string;
}

/** Optional parameters. */
export interface RunbookListOptionalParams
  extends coreClient.OperationOptions {}

/** Contains response data for the runbookList operation. */
export type RunbookListResponse = Runbook[];

/** Optional parameters. */
export interface RunbookCreateOptionalParams
  extends coreClient.OperationOptions {
  body?: Runbook;
}

/** Contains response data for the runbookCreate operation. */
export type RunbookCreateResponse = Runbook;

/** Optional parameters. */
export interface RunbookGetOptionalParams extends coreClient.OperationOptions {}

/** Contains response data for the runbookGet operation. */
export type RunbookGetResponse = Runbook;

/** Optional parameters. */
export interface RunbookUpdateOptionalParams
  extends coreClient.OperationOptions {
  body?: Runbook;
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
