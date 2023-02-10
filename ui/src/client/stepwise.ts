import * as coreClient from "@azure/core-client";
import * as Parameters from "./models/parameters";
import * as Mappers from "./models/mappers";
import {
  StepwiseOptionalParams,
  RunbookListOptionalParams,
  RunbookListResponse,
  RunbookCreateOptionalParams,
  RunbookCreateResponse,
  RunbookGetOptionalParams,
  RunbookGetResponse,
  RunbookUpdateOptionalParams,
  RunbookDeleteOptionalParams
} from "./models";

export class Stepwise extends coreClient.ServiceClient {
  $host: string;

  /**
   * Initializes a new instance of the Stepwise class.
   * @param $host server parameter
   * @param options The parameter options
   */
  constructor($host: string, options?: StepwiseOptionalParams) {
    if ($host === undefined) {
      throw new Error("'$host' cannot be null");
    }

    // Initializing default values for options
    if (!options) {
      options = {};
    }
    const defaults: StepwiseOptionalParams = {
      requestContentType: "application/json; charset=utf-8"
    };

    const packageDetails = `azsdk-js-stepwise/1.0.0-beta.1`;
    const userAgentPrefix =
      options.userAgentOptions && options.userAgentOptions.userAgentPrefix
        ? `${options.userAgentOptions.userAgentPrefix} ${packageDetails}`
        : `${packageDetails}`;

    const optionsWithDefaults = {
      ...defaults,
      ...options,
      userAgentOptions: {
        userAgentPrefix
      },
      endpoint: options.endpoint ?? options.baseUri ?? "{$host}"
    };
    super(optionsWithDefaults);
    // Parameter assignments
    this.$host = $host;
  }

  /** @param options The options parameters. */
  runbookList(
    options?: RunbookListOptionalParams
  ): Promise<RunbookListResponse> {
    return this.sendOperationRequest({ options }, runbookListOperationSpec);
  }

  /** @param options The options parameters. */
  runbookCreate(
    options?: RunbookCreateOptionalParams
  ): Promise<RunbookCreateResponse> {
    return this.sendOperationRequest({ options }, runbookCreateOperationSpec);
  }

  /**
   * @param id
   * @param options The options parameters.
   */
  runbookGet(
    id: number,
    options?: RunbookGetOptionalParams
  ): Promise<RunbookGetResponse> {
    return this.sendOperationRequest({ id, options }, runbookGetOperationSpec);
  }

  /**
   * @param id
   * @param options The options parameters.
   */
  runbookUpdate(
    id: number,
    options?: RunbookUpdateOptionalParams
  ): Promise<void> {
    return this.sendOperationRequest(
      { id, options },
      runbookUpdateOperationSpec
    );
  }

  /**
   * @param id
   * @param options The options parameters.
   */
  runbookDelete(
    id: number,
    options?: RunbookDeleteOptionalParams
  ): Promise<void> {
    return this.sendOperationRequest(
      { id, options },
      runbookDeleteOperationSpec
    );
  }
}
// Operation Specifications
const serializer = coreClient.createSerializer(Mappers, /* isXml */ false);

const runbookListOperationSpec: coreClient.OperationSpec = {
  path: "/api/runbook",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: {
        type: {
          name: "Sequence",
          element: { type: { name: "Composite", className: "RunbookDto" } }
        }
      }
    }
  },
  urlParameters: [Parameters.$host],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookCreateOperationSpec: coreClient.OperationSpec = {
  path: "/api/runbook",
  httpMethod: "POST",
  responses: {
    200: {
      bodyMapper: Mappers.RunbookDto
    }
  },
  requestBody: Parameters.body,
  urlParameters: [Parameters.$host],
  headerParameters: [Parameters.accept, Parameters.contentType],
  mediaType: "json",
  serializer
};
const runbookGetOperationSpec: coreClient.OperationSpec = {
  path: "/api/runbook/{id}",
  httpMethod: "GET",
  responses: {
    200: {
      bodyMapper: Mappers.RunbookDto
    }
  },
  urlParameters: [Parameters.$host, Parameters.id],
  headerParameters: [Parameters.accept],
  serializer
};
const runbookUpdateOperationSpec: coreClient.OperationSpec = {
  path: "/api/runbook/{id}",
  httpMethod: "PUT",
  responses: { 200: {} },
  requestBody: Parameters.body1,
  urlParameters: [Parameters.$host, Parameters.id],
  headerParameters: [Parameters.contentType],
  mediaType: "json",
  serializer
};
const runbookDeleteOperationSpec: coreClient.OperationSpec = {
  path: "/api/runbook/{id}",
  httpMethod: "DELETE",
  responses: { 200: {} },
  urlParameters: [Parameters.$host, Parameters.id],
  serializer
};
