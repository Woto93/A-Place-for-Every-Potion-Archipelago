def family_order(rng, choice):
    order = list(range(13))
    if choice == 1:
        rng.shuffle(order)
    else:
        first = 0 if choice == 0 else choice - 1
        if first not in order:
            raise ValueError("Invalid starting family")
        order.remove(first)
        rng.shuffle(order)
        order.insert(0, first)
    return order
