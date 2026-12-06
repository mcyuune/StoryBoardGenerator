from anthropic import Anthropic

MAX_ITERATIONS = 10


def run_agent(
    client: Anthropic,
    model: str,
    messages: list,
    tools: list,
    execute_tool
):
    for iteration in range(MAX_ITERATIONS):

        response = client.messages.create(
            model=model,
            max_tokens=4000,
            tools=tools,
            messages=messages
        )

        messages.append({
            "role": "assistant",
            "content": response.content
        })

        match response.stop_reason:
            case "end_turn":
                return response

            case "tool_use":
                pass

            case "max_tokens":
                raise RuntimeError("Model output was truncated")

            case "refusal":
                raise RuntimeError("Model refused the request")

            case _:
                raise RuntimeError(
                    f"Unexpected stop reason: {response.stop_reason}"
                )

        tool_results = execute_tool_calls(
            response, execute_tool
        )

        messages.append({
            "role": "user",
            "content": tool_results
        })

    raise RuntimeError("Maximum iterations reached")

            
def execute_tool_calls(response, execute_tool) -> list:
    tool_results = []

    for block in response.content:
        if block.type != "tool_use":
            continue

        result = execute_tool(block.name, block.input)

        tool_results.append({
            "type": "tool_result",
            "tool_use_id": block.id,
            "content": result
        })

    if not tool_results:
        raise RuntimeError("No tool calls found")

    return tool_results