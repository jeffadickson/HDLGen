`timescale 1ns/1ps
module hdlgen_mmcm_demo (input wire clk, input wire rst, input wire in_valid,
    input wire [1:0] sel, input wire signed [15:0] x,
    output reg out_valid, output reg signed [22:0] y);
    wire signed [22:0] n_0 = {{7{x[15]}}, x}; // coeff = 1
    wire signed [22:0] n_1 = (n_0 <<< 2); // coeff = 4
    wire signed [22:0] n_2 = (n_1 + n_0); // coeff = 5
    wire signed [22:0] n_3 = (n_0 <<< 3); // coeff = 8
    wire signed [22:0] n_4 = (n_3 + n_2); // coeff = 13
    wire signed [22:0] n_5 = (n_0 <<< 4); // coeff = 16
    wire signed [22:0] n_6 = (n_5 + n_4); // coeff = 29
    wire signed [22:0] n_7 = (n_5 + n_6); // coeff = 45
    wire signed [22:0] n_8 = (-n_7); // coeff = -45
    reg signed [22:0] mux_out;
    always @(*) begin
        case (sel)
            2'd0: mux_out = n_2;
            2'd1: mux_out = n_4;
            2'd2: mux_out = n_6;
            2'd3: mux_out = n_8;
            default: mux_out = 23'd0;
        endcase
    end
    always @(posedge clk) begin
        if (rst) begin out_valid <= 1'b0; y <= 23'd0; end
        else begin out_valid <= in_valid; y <= mux_out; end
    end
endmodule
