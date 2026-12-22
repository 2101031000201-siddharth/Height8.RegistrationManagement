def print_height8(limit):
    """Print and return numbers from 1 to limit with Height8 substitution rules."""
    if isinstance(limit, bool) or not isinstance(limit, int):
        raise TypeError("limit must be an integer.")

    if limit <= 0:
        return []

    result = []
    for i in range(1, limit + 1):
        if i % 15 == 0:
            value = "Height8"
        elif i % 3 == 0:
            value = "Hei"
        elif i % 5 == 0:
            value = "ght"
        else:
            value = str(i)

        print(value)
        result.append(value)

    return result


if __name__ == "__main__":
    print_height8(15)
